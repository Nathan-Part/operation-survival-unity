using System;
using System.Collections;
using Game.Data;
using Game.Data.Rules;
using UnityEngine;

namespace Game.Runtime
{
    /// Tir automatique (D1) + tir manuel E (parité web, coexistence actée) :
    /// raycast hitscan depuis le centre caméra, pellets indépendants pour les shotguns.
    public class WeaponController : MonoBehaviour
    {
        public Camera aimCamera;
        public LayerMask hitMask = ~0;

        /// Posés chaque frame par PlayerInputBridge (E maintenu / Q maintenu).
        [NonSerialized] public bool FireHeld;
        [NonSerialized] public bool AimHeld;

        /// Branchés par SliceBootstrap : adrénaline (PV du joueur), précision (immobile).
        public PlayerHealth health;
        public PlayerMotor motor;

        /// Surchauffe : suit l'arme tenue, y compris ramassée en cours de partie.
        public bool isLmg => Weapon != null && Weapon.id == "lmg";

        /// Entraînement (Lot 7, T24) : jamais de chargeur vide — rechargé après chaque coup, désactive le reload.
        public bool infiniteAmmo;

        /// Power-ups (web #34+, Lot 5) : dmgx2 (DamageMult) et rapid (CooldownMult), branché par SliceBootstrap.
        public PowerUpRuntime powerups;
        OverheatModel overheat = new OverheatModel();

        AmmoModel ammo;
        int baseMag;
        float cooldownRemaining;
        bool wasReloading;
        bool firePrev;
        Coroutine burstRoutine;

        public WeaponData Weapon { get; private set; }

        /// Mode de tir du tir MANUEL (E/clic) — T (burst) / P (semi) ; l'auto-fire mobile (D1) reste full-auto, indépendant.
        public FireMode Mode { get; private set; }

        // Stats effectives = fiche × formules d'upgrade (niveau depuis la save) — la fiche SO n'est jamais mutée
        public float EffectiveCooldown { get; private set; }
        public float EffectiveDmgMult { get; private set; }
        public float EffectiveRecoil { get; private set; }

        // Masque et ensemble (GearRules), posés avant Init : temps de rechargement et dispersion.
        [NonSerialized] public float reloadMult = 1f, spreadMult = 1f;
        public float ReloadSeconds => Weapon != null ? Weapon.reload * reloadMult : 0f;

        public event Action<int, int> AmmoChanged;
        public event Action<bool> ReloadingChanged;
        public event Action Fired;                                       // chaque coup parti : recul, muzzle flash, kick caméra
        public event Action<HitZone, bool, EnemyHealth> HitConfirmed;    // zone, killed, cible : hitmarker/kill feed/callouts
        public event Action<Vector3> TracerRequested;                    // point d'impact ou fin de portée (l'origine vient du viewmodel)
        public event Action<int, int> LongShot;                          // argent, xp — tir confirmé à ≥ 30 m (web #)
        public event Action<FireMode> ModeChanged;                       // T (burst) / P (semi) : indicateur HUD

        public void Init(WeaponData weapon, WeaponUpgradeLevels levels = default)
        {
            if (burstRoutine != null)
            {
                StopCoroutine(burstRoutine);
                burstRoutine = null;
            }
            Weapon = weapon;
            overheat = new OverheatModel(); // l'arme arrive froide
            EffectiveCooldown = UpgradeFormulas.WeaponCooldown(weapon.cooldown, levels.fireRate);
            EffectiveDmgMult = UpgradeFormulas.WeaponDamageMult(weapon.dmgMult, levels.damage);
            EffectiveRecoil = UpgradeFormulas.WeaponRecoil(weapon.recoil, levels.recoil);
            baseMag = UpgradeFormulas.WeaponMag(weapon.mag, levels.mag);
            ammo = new AmmoModel(baseMag, ReloadSeconds);
            Mode = FireModeModel.Default(weapon.id, weapon.semiAuto);
            AmmoChanged?.Invoke(ammo.InMag, ammo.MagSize);
        }

        /// Touché depuis un véhicule : marqueur, son et fil des éliminations comme pour l'arme à pied.
        public void ReportVehicleHit(HitZone zone, bool killed, EnemyHealth enemy) => HitConfirmed?.Invoke(zone, killed, enemy);

        public void RequestReload()
        {
            if (Weapon != null) ammo.StartReload();
        }

        void SetMode(FireMode mode)
        {
            if (Mode == mode) return;
            if (mode != FireMode.Burst && burstRoutine != null)
            {
                StopCoroutine(burstRoutine);
                burstRoutine = null;
            }
            Mode = mode;
            ModeChanged?.Invoke(Mode);
        }

        /// Coupe la coroutine de rafale en cours si le composant est désactivé (mort du joueur, swap d'arme...) :
        /// enabled = false n'arrête PAS les coroutines déjà démarrées, il faut le faire explicitement.
        void OnDisable()
        {
            if (burstRoutine != null)
            {
                StopCoroutine(burstRoutine);
                burstRoutine = null;
            }
        }

        /// T : bascule Auto ↔ Burst (uniquement sur les armes qui le permettent, web #).
        public void ToggleBurst()
        {
            if (Weapon == null || !FireModeModel.CanToggleBurst(Weapon.id)) return;
            SetMode(Mode == FireMode.Burst ? FireMode.Auto : FireMode.Burst);
        }

        /// P : bascule Auto ↔ Semi (sauf armes en semi-auto forcé, web #).
        public void ToggleSemi()
        {
            if (Weapon == null || FireModeModel.ForcesSemi(Weapon.id)) return;
            SetMode(Mode == FireMode.Semi ? FireMode.Auto : FireMode.Semi);
        }

        void Update()
        {
            if (Weapon == null || aimCamera == null) return;
            float dt = Time.deltaTime;

            int mag = baseMag * (powerups != null ? powerups.MagMult : 1); // extended_mag (web #95)
            if (mag != ammo.MagSize)
            {
                ammo.Resize(mag);
                AmmoChanged?.Invoke(ammo.InMag, ammo.MagSize);
            }
            ammo.Tick(dt);
            if (wasReloading != ammo.IsReloading)
            {
                wasReloading = ammo.IsReloading;
                ReloadingChanged?.Invoke(ammo.IsReloading);
                AmmoChanged?.Invoke(ammo.InMag, ammo.MagSize);
            }
            cooldownRemaining -= dt;

            if (isLmg) overheat.Tick(Time.time);

            Ray center = aimCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            bool onTarget = false;
            float distance = 0f;
            if (AimCast(center, out RaycastHit hit))
            {
                onTarget = hit.collider.GetComponentInParent<EnemyHealth>() != null;
                distance = hit.distance;
            }

            bool ammoReady = !ammo.IsReloading && ammo.InMag > 0;
            bool auto = AutoFireDecider.ShouldFire(onTarget, distance, Weapon.range, cooldownRemaining, ammoReady);
            bool weaponCanFire = !isLmg || overheat.CanFire;
            bool fireEdge = FireHeld && !firePrev;
            firePrev = FireHeld;

            if (auto && weaponCanFire)
            {
                Fire(); // tir auto mobile (D1) : full-auto, indépendant du mode de tir manuel
            }
            else if (weaponCanFire && cooldownRemaining <= 0f && ammoReady)
            {
                switch (Mode)
                {
                    case FireMode.Semi:
                        if (fireEdge || (FireHeld && powerups != null && powerups.FullAuto)) Fire(); // full_auto (web #154) ; sinon un coup par appui, jamais par frame maintenue
                        break;
                    case FireMode.Burst:
                        if (fireEdge && burstRoutine == null) burstRoutine = StartCoroutine(BurstRoutine());
                        break;
                    default: // Auto : comportement manuel historique, tire tant que E est maintenu
                        if (FireHeld) Fire();
                        break;
                }
            }

            if (ammo.InMag == 0 && !ammo.IsReloading)
                ammo.StartReload(); // l'événement ReloadingChanged partira au prochain Update via wasReloading
        }

        /// Zone de feu à l'impact (munitions incendiaires) — créée par ConsumableThrower.
        public event Action<Vector3> IgniteRequested;

        /// Balle perdue dans un mur : petite chance de rebondir sur un ennemi proche (web #101).
        void TryRicochet(RaycastHit wall, Vector3 direction, float dmgMult)
        {
            if (powerups == null || powerups.waves == null) return;
            if (UnityEngine.Random.value > CombatModifiers.RicochetChance * powerups.RicochetMult) return;
            var reflected = Vector3.Reflect(direction, wall.normal);
            foreach (var enemy in powerups.waves.Alive)
            {
                if (enemy == null || enemy.IsDead || !CombatModifiers.InRicochetCone(wall.point, reflected, enemy.transform.position)) continue;
                var body = enemy.transform.position + Vector3.up;
                TracerRequested?.Invoke(body);
                enemy.TakeHit(body, dmgMult * CombatModifiers.RicochetDamageMult, wall.point);
                return; // la liste des vivants a pu changer : on s'arrête au premier touché
            }
        }

        /// Effets de munitions des power-ups, une fois le coup confirmé (web fireRay).
        void ApplyAmmoPowerUps(EnemyHealth enemy, RaycastHit hit, Ray ray, int healthBefore, bool lucky)
        {
            if (powerups == null) return;
            if (lucky) CalloutEvents.Raise("COUP CHANCEUX!");
            powerups.OnDamageDealt(healthBefore - enemy.Health);
            if (powerups.Incendiary) IgniteRequested?.Invoke(hit.point);
            if (powerups.Explosive && powerups.waves != null)
                foreach (var other in new System.Collections.Generic.List<EnemyHealth>(powerups.waves.Alive))
                {
                    if (other == null || other == enemy || other.IsDead) continue;
                    if (Vector3.Distance(other.transform.position, hit.point) < PowerUpRuntime.ExplosiveRadius)
                        other.ApplyDamage(PowerUpRuntime.ExplosiveDamage);
                }
            if (!powerups.Piercing) return;
            var behind = Physics.RaycastAll(hit.point, ray.direction, Weapon.range - hit.distance, hitMask);
            Array.Sort(behind, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var next in behind)
            {
                var second = next.collider.GetComponentInParent<EnemyHealth>();
                if (second == enemy) continue;
                if (second != null) second.TakeHit(next.point, EffectiveDmgMult * powerups.DamageMult, ray.origin);
                break; // un mur ou le 2e ennemi arrête la balle
            }
        }

        /// En vue à la 3e personne, viser un peu bas fait passer le rayon par le joueur lui-même : son corps n'arrête pas ses balles.
        bool AimCast(Ray ray, out RaycastHit hit)
        {
            if (!Physics.Raycast(ray, out hit, Weapon.range, hitMask)) return false;
            if (motor == null || !hit.transform.IsChildOf(motor.transform)) return true;
            float done = hit.distance + 0.01f; // reparti de l'intérieur, le rayon ignore ce collider
            if (!Physics.Raycast(ray.GetPoint(done), ray.direction, out hit, Weapon.range - done, hitMask)) return false;
            hit.distance += done;
            return true;
        }

        /// Burst manuel (T) : BurstSize coups espacés de BurstDelay, s'arrête si les munitions manquent en cours de rafale.
        IEnumerator BurstRoutine()
        {
            for (int i = 0; i < FireModeModel.BurstSize; i++)
            {
                if (i > 0)
                {
                    yield return new WaitForSeconds(FireModeModel.BurstDelay);
                    while (cooldownRemaining > 0f) yield return null; // respecte la cadence de l'arme
                }
                bool ammoReady = !ammo.IsReloading && ammo.InMag > 0;
                if (!ammoReady) break; // arrêt anticipé : plus de munitions en cours de rafale
                Fire();
            }
            burstRoutine = null;
        }

        void Fire()
        {
            if (!ammo.TryConsume()) return;
            cooldownRemaining = EffectiveCooldown * (powerups != null ? powerups.CooldownMult : 1f); // web: rapid ×1.8 cadence

            bool precision = AimHeld && (motor == null || !motor.IsMoving);
            bool adrenaline = health != null && CombatModifiers.IsAdrenaline(health.Health, health.MaxHealth);
            float dmgMult = EffectiveDmgMult * CombatModifiers.DamageMult(adrenaline, precision) * (powerups != null ? powerups.DamageMult : 1f); // web: dmgx2
            bool longShotAwarded = false;

            bool moving = motor != null && motor.IsMoving;
            float moveSpread = CombatModifiers.SpreadRadius(CombatModifiers.MoveSpread(
                AimHeld, moving, motor != null && motor.IsRunning, powerups != null && powerups.SteadyAim));

            int pellets = Mathf.Max(1, Weapon.pellets);
            for (int i = 0; i < pellets; i++)
            {
                Vector2 spread = UnityEngine.Random.insideUnitCircle * ((EffectiveRecoil * 0.01f + moveSpread) * spreadMult);
                Ray ray = aimCamera.ViewportPointToRay(new Vector3(0.5f + spread.x, 0.5f + spread.y, 0f));
                if (AimCast(ray, out RaycastHit hit))
                {
                    TracerRequested?.Invoke(hit.point);
                    var barrel = hit.collider.GetComponentInParent<ExplosiveBarrel>();
                    if (barrel != null) { barrel.Explode(); continue; } // web #41
                    var wreck = hit.collider.GetComponentInParent<Wreckable>();
                    if (wreck != null) { wreck.TakeDamage(Wreckable.ShotDamage * dmgMult); continue; }
                    var enemy = hit.collider.GetComponentInParent<EnemyHealth>();
                    if (enemy != null)
                    {
                        bool lucky = powerups != null && powerups.RollLucky();
                        int before = enemy.Health;
                        var result = enemy.TakeHit(hit.point, lucky ? dmgMult * PowerUpRuntime.LuckyMult : dmgMult, ray.origin);
                        if (result.valid && !result.blocked) ApplyAmmoPowerUps(enemy, hit, ray, before, lucky);
                        if (result.blocked) CalloutEvents.Raise("BLOQUÉ!"); // bouclier frontal (web #119)
                        else if (result.valid)
                        {
                            HitConfirmed?.Invoke(result.zone, result.killed, enemy);
                            if (!longShotAwarded && CombatModifiers.IsLongShot(hit.distance))
                            {
                                longShotAwarded = true;
                                LongShot?.Invoke(CombatModifiers.LongShotMoney, CombatModifiers.LongShotXp);
                            }
                        }
                    }
                    else TryRicochet(hit, ray.direction, dmgMult);
                }
                else
                {
                    TracerRequested?.Invoke(ray.origin + ray.direction * Weapon.range);
                }
            }

            if (isLmg) overheat.OnShot(Time.time);
            if (infiniteAmmo) ammo.Refill(); // entraînement (T24) : jamais à sec, jamais de rechargement

            Fired?.Invoke();
            AmmoChanged?.Invoke(ammo.InMag, ammo.MagSize);
        }
    }
}
