using System.Collections.Generic;
using UnityEngine;

namespace Game.Runtime
{
    /// Canon et roquettes du HX-47 : partent des bouches du modèle vers le point visé au centre de l'écran.
    /// Dégâts, traits de balle, explosions, score et sons sont ceux du reste du jeu.
    public class HelicopterWeapons : MonoBehaviour
    {
        const float GunCone = 50f, RocketCone = 45f; // degrés autour de l'avant : assez pour viser le sol proche, jamais derrière soi
        const float AimFar = 120f;

        public HelicopterArms Arms { get; } = new HelicopterArms();

        /// Posés à chaque image par VehicleDriver, remis à zéro dès qu'on descend.
        [System.NonSerialized] public bool GunHeld;
        [System.NonSerialized] public bool RocketsPressed;
        [System.NonSerialized] public Ray AimRay;

        Vehicle vehicle;
        Transform gun, barrel;
        float barrelSpeed;
        Transform[] pods;
        int nextPod;
        MuzzleFlash flash;
        WeaponController playerWeapon;
        WaveManager waves;
        TracerPool tracers;

        public void Init(Vehicle vehicle, Transform gun, Transform podL, Transform podR)
        {
            this.vehicle = vehicle;
            this.gun = gun != null ? gun : transform;
            barrel = vehicle.Node("Gun_Barrel");
            pods = new[] { podL != null ? podL : this.gun, podR != null ? podR : this.gun };
        }

        public void Bind(WeaponController playerWeapon, WaveManager waves)
        {
            this.playerWeapon = playerWeapon;
            this.waves = waves;
        }

        public void Cease() { GunHeld = false; RocketsPressed = false; }

        void Update()
        {
            if (Time.deltaTime <= 0f) { RocketsPressed = false; return; } // pause
            Arms.Tick(Time.deltaTime);
            bool spins = GunHeld && vehicle.Flying && !Arms.Overheated;
            barrelSpeed = Mathf.MoveTowards(barrelSpeed, spins ? 1400f : 0f, 2800f * Time.deltaTime);
            if (barrel != null && barrelSpeed > 0f) barrel.Rotate(0f, 0f, barrelSpeed * Time.deltaTime, Space.Self);
            bool rockets = RocketsPressed;
            RocketsPressed = false;
            if (Vehicle.Occupied != vehicle || !vehicle.Flying || vehicle.Falling) return; // au sol, les armes sont verrouillées
            if (GunHeld && Arms.TryFireGun()) FireGun();
            if (!rockets) return;
            for (int i = Arms.TryFireRockets(); i > 0; i--) LaunchRocket();
        }

        Vector3 AimPoint()
        {
            // on part du niveau de l'appareil : un mur entre la caméra et lui ne compte pas
            float skip = Mathf.Max(0f, Vector3.Dot(vehicle.transform.position - AimRay.origin, AimRay.direction));
            var from = AimRay.origin + AimRay.direction * skip;
            return vehicle.Cast(from, AimRay.direction, AimFar, out var hit, true) ? hit.point : from + AimRay.direction * AimFar;
        }

        Vector3 Direction(Transform muzzle, float cone) =>
            Vector3.RotateTowards(vehicle.transform.forward, (AimPoint() - muzzle.position).normalized, cone * Mathf.Deg2Rad, 0f);

        /// La bouche peut dépasser dans un mur qu'on frôle : le coup s'arrête alors avant.
        bool MuzzleBlocked(Transform muzzle, out RaycastHit hit)
        {
            var from = vehicle.transform.position + Vector3.up * 1.2f;
            var to = muzzle.position - from;
            return vehicle.Cast(from, to.normalized, to.magnitude, out hit);
        }

        void FireGun()
        {
            if (flash == null) flash = MuzzleFlash.Create(gun, Vector3.zero, 0.6f);
            flash.Flash();
            AudioKit.Instance?.Play("shot");
            if (tracers == null) tracers = FindAnyObjectByType<TracerPool>();

            if (MuzzleBlocked(gun, out _)) return;
            var direction = Direction(gun, GunCone) + Random.insideUnitSphere * 0.008f;
            if (!vehicle.Cast(gun.position, direction, HelicopterArms.GunRange, out var hit, true))
            {
                if (tracers != null) tracers.Show(gun.position, gun.position + direction * HelicopterArms.GunRange);
                return;
            }
            if (tracers != null) tracers.Show(gun.position, hit.point);
            var drum = hit.collider.GetComponentInParent<ExplosiveBarrel>();
            if (drum != null) { drum.Explode(); return; }
            var wreck = hit.collider.GetComponentInParent<Wreckable>();
            if (wreck != null) { wreck.TakeDamage(Wreckable.ShotDamage * HelicopterArms.GunDamageMult * PowerUp); return; }
            var enemy = hit.collider.GetComponentInParent<EnemyHealth>();
            if (enemy == null) return;
            var result = enemy.TakeHit(hit.point, HelicopterArms.GunDamageMult * PowerUp, gun.position);
            if (result.blocked) CalloutEvents.Raise("BLOQUÉ!");
            else if (result.valid && playerWeapon != null) playerWeapon.ReportVehicleHit(result.zone, result.killed, enemy);
        }

        float PowerUp => playerWeapon != null && playerWeapon.powerups != null ? playerWeapon.powerups.DamageMult : 1f;

        void LaunchRocket()
        {
            var pod = pods[nextPod++ % pods.Length];
            AudioKit.Instance?.Play("melee");
            if (MuzzleBlocked(pod, out var wall)) { Explode(wall.point + wall.normal * 0.2f); return; }
            HelicopterRocket.Launch(vehicle, pod.position, Direction(pod, RocketCone), Explode);
        }

        /// Même explosion que les barils, sauf qu'un mur protège.
        void Explode(Vector3 center)
        {
            EnemySpecials.ExplosionFlash(center, HelicopterArms.RocketRadius);
            ExplosiveBarrel.ExplodeNear(center, HelicopterArms.RocketRadius);
            if (waves == null) return;
            var exposed = new List<EnemyHealth>();
            foreach (var e in waves.Alive)
            {
                if (e == null || e.IsDead) continue;
                var to = e.transform.position + Vector3.up - center;
                if (to.magnitude > HelicopterArms.RocketRadius + 1f || vehicle.Cast(center, to.normalized, to.magnitude, out _)) continue;
                exposed.Add(e);
            }
            var before = exposed.ConvertAll(e => e.Health);
            AreaDamage.Apply(exposed, center, HelicopterArms.RocketRadius, HelicopterArms.RocketDamage * PowerUp);
            for (int i = 0; i < exposed.Count; i++)
                if (exposed[i] != null && exposed[i].Health < before[i] && playerWeapon != null)
                    playerWeapon.ReportVehicleHit(HitZone.Torso, exposed[i].IsDead, exposed[i]);
        }
    }

    /// Roquette : file tout droit, explose au premier obstacle ou en bout de course.
    public class HelicopterRocket : MonoBehaviour
    {
        const float Life = 3f;
        Vehicle from;
        Vector3 direction;
        System.Action<Vector3> explode;
        float left = Life;

        public static void Launch(Vehicle from, Vector3 origin, Vector3 direction, System.Action<Vector3> explode)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "Rocket";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetPositionAndRotation(origin, Quaternion.LookRotation(direction) * Quaternion.Euler(90f, 0f, 0f));
            go.transform.localScale = new Vector3(0.12f, 0.35f, 0.12f);
            go.GetComponent<Renderer>().material.color = new Color(0.2f, 0.21f, 0.22f);
            var trail = go.AddComponent<TrailRenderer>();
            trail.time = 0.35f; trail.startWidth = 0.22f; trail.endWidth = 0f;
            trail.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
            trail.startColor = new Color(1f, 0.7f, 0.3f, 0.9f); trail.endColor = new Color(0.6f, 0.6f, 0.6f, 0f);
            var rocket = go.AddComponent<HelicopterRocket>();
            rocket.from = from; rocket.direction = direction.normalized; rocket.explode = explode;
        }

        void Update()
        {
            float step = HelicopterArms.RocketSpeed * Time.deltaTime;
            if (step <= 0f) return;
            left -= Time.deltaTime;
            if (from != null && from.Cast(transform.position, direction, step, out var hit, true)) Burst(hit.point + hit.normal * 0.2f);
            else if (left <= 0f) Burst(transform.position);
            else transform.position += direction * step;
        }

        void Burst(Vector3 at) { explode?.Invoke(at); Destroy(gameObject); }
    }
}
