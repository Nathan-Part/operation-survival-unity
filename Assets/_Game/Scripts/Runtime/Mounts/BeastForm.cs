using Game.Data;
using UnityEngine;

namespace Game.Runtime
{
    /// Bonus « Forme bestiale » : le joueur devient la créature violette quelques secondes (durée dans la fiche du bonus).
    /// Il garde son corps à pied (même CharacterController), donc il ne peut pas se retrouver coincé.
    /// Griffes et bond à la place de l'arme ; ni soin, ni cumul avec berserk, vitesse, gilet ou bouclier (voir PowerUpRuntime).
    public class BeastForm : MonoBehaviour
    {
        public const string Id = "beast_form";
        public const float Reach = 2.6f, ClawCooldown = 0.45f, ClawHpShare = 0.5f, BossShare = 0.5f, LeapCooldown = 3f;
        public const int MaxTargets = 3;
        const float Height = 1.35f, Cone = 0.35f, HitDelay = 0.16f, LeapHitDelay = 0.38f, AttackSeconds = 0.4f, MaxStrideRate = 2.6f;

        PlayerMotor motor;
        PlayerHealth health;
        WeaponController weapon;
        PlayerViewController view;
        PlayerDance dance;
        PlayerMount mount;
        PowerUpRuntime powerups;
        WaveManager waves;
        PlaceholderLibrary props;
        AudioKit audioKit;

        GameObject visual;
        AnimationDriver driver;
        ViewMode viewBefore;
        Vector3 lastPosition;
        float nextClaw, nextLeap, hitAt = -1f, attackEnds, speed;

        public bool Active { get; private set; }
        /// Posé chaque frame par PlayerInputBridge.
        [System.NonSerialized] public bool AttackHeld;

        public static BeastForm Install(PlayerMotor motor, PlayerLook look, PlayerHealth health, WeaponController weapon, PlayerViewController view,
            PlayerDance dance, PlayerAvatar avatar, PowerUpRuntime powerups, WaveManager waves, PlaceholderLibrary props, AudioKit audioKit)
        {
            var beast = motor.gameObject.AddComponent<BeastForm>();
            beast.motor = motor; beast.health = health; beast.weapon = weapon; beast.view = view; beast.dance = dance;
            beast.powerups = powerups; beast.waves = waves; beast.props = props; beast.audioKit = audioKit;
            beast.mount = PlayerMount.For(motor, look, health, weapon, view, dance, avatar);
            health.Died += beast.End; // avant PlayerViewController (abonné dans son Start)
            powerups.Refuses = id => id == Id && (beast.Active || beast.mount.IsMounted || health.Health <= 0f);
            return beast;
        }

        void Update()
        {
            if (powerups == null) return;
            bool wanted = powerups.IsActive(Id) && health.Health > 0f;
            if (wanted && !Active && !mount.IsMounted) Begin();
            else if (!wanted && Active) End();
            if (!Active || Time.timeScale == 0f) return;

            var moved = transform.position - lastPosition; moved.y = 0f;
            lastPosition = transform.position;
            speed = Mathf.Lerp(speed, moved.magnitude / Mathf.Max(1e-4f, Time.deltaTime), 1f - Mathf.Exp(-14f * Time.deltaTime));

            // Comme les armes, les griffes partent seules sur un ennemi à portée (indispensable au tactile).
            if (Time.time >= nextClaw && (AttackHeld || MeleeArc.Nearest(waves, transform, Reach, Cone) != null)) Claw();
            if (hitAt > 0f && Time.time >= hitAt) { hitAt = -1f; Hit(); }
            Animate();
        }

        void Begin()
        {
            Active = true;
            mount.Locked = true;
            dance?.Stop();
            weapon.FireHeld = weapon.AimHeld = view.AimHeld = false;
            weapon.enabled = false;
            viewBefore = view.Mode;
            view.HideBody = true;
            view.SetMode(ViewMode.Third);
            lastPosition = transform.position; speed = 0f; hitAt = -1f; nextClaw = Time.time + 0.2f; nextLeap = 0f;
            if (props != null && props.petModel != null)
            {
                visual = new GameObject("BeastVisual");
                visual.transform.SetParent(transform, false);
                var model = Instantiate(props.petModel, visual.transform);
                foreach (var c in model.GetComponentsInChildren<Collider>()) c.enabled = false;
                PetController.FitToGround(model.transform, visual.transform, Height);
                if (props.petAnimations != null)
                {
                    var animator = model.GetComponent<Animator>();
                    if (animator == null) animator = model.AddComponent<Animator>();
                    driver = model.AddComponent<AnimationDriver>();
                    driver.Bind(animator, props.petAnimations);
                }
            }
            if (audioKit != null) audioKit.Play("melee");
        }

        /// Retour exact à l'état d'avant : arme, vue et corps ; mort comprise.
        public void End()
        {
            if (!Active) return;
            Active = false;
            AttackHeld = false;
            mount.Locked = false;
            powerups.Cancel(Id);
            if (visual != null) Destroy(visual);
            visual = null; driver = null;
            weapon.enabled = true;
            view.HideBody = false;
            view.SetMode(viewBefore);
        }

        void OnDestroy() { if (mount != null && Active) mount.Locked = false; }

        void Claw()
        {
            nextClaw = Time.time + ClawCooldown;
            hitAt = Time.time + HitDelay;
            PlayAttack();
        }

        /// Bond : saut et ruée ensemble, coup de griffes à l'arrivée.
        public void Leap()
        {
            if (!Active || Time.time < nextLeap) return;
            nextLeap = Time.time + LeapCooldown;
            nextClaw = Mathf.Max(nextClaw, Time.time + LeapHitDelay + 0.1f);
            hitAt = Time.time + LeapHitDelay;
            motor.RequestDash();
            motor.RequestJump();
            PlayAttack();
        }

        void PlayAttack()
        {
            attackEnds = Time.time + AttackSeconds;
            if (driver != null && props.petAnimations.attack != null)
            {
                driver.PlayOneShot(props.petAnimations.attack, 0.05f, null);
                driver.SetRate(Mathf.Max(1f, props.petAnimations.attack.length / AttackSeconds));
            }
            if (audioKit != null) audioKit.Play("melee");
        }

        void Hit()
        {
            int left = MaxTargets;
            var alive = waves.Alive;
            for (int i = alive.Count - 1; i >= 0 && left > 0; i--) // à rebours : un mort quitte la liste
            {
                var e = alive[i];
                if (!MeleeArc.InArc(e, transform, Reach, Cone, out _)) continue;
                left--;
                bool boss = e.Data != null && e.Data.id == "boss";
                e.ApplyDamage(MeleeArc.ShareOfBaseHp(e, ClawHpShare * (boss ? BossShare : 1f)));
                weapon.ReportVehicleHit(HitZone.Torso, e.IsDead, e);
            }
        }

        void Animate()
        {
            if (driver == null || Time.time < attackEnds) return;
            if (speed < 0.3f && driver.HasClip(AnimRole.Idle)) { driver.Play(AnimRole.Idle, 0.2f); return; }
            driver.Play(AnimRole.Walk, 0.12f);
            driver.SetRate(Mathf.Min(MaxStrideRate, speed / (props.petStrideSpeed * Height / PetController.TargetHeight)));
        }
    }
}
