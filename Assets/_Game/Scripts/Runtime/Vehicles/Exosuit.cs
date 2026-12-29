using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Runtime
{
    /// Le robot dans la scène : arrivée, marche, visée du torse, canon et poing. Piloté par ExosuitPilot.
    /// Blindage = Wreckable : quand le feu prend (blindage à zéro), le pilote sort et le robot saute quelques secondes après.
    public class Exosuit : MonoBehaviour
    {
        public enum Phase { Arriving, Ready, Piloted, Off }

        const float Radius = 0.85f, Height = 2.8f; // 2,9 m : ne passe pas les portes, reste dehors
        const float TorsoReach = 65f, PitchReach = 40f;
        const float ArrivalSeconds = 1.7f, PunchDelay = 0.35f;

        public Phase State { get; private set; } = Phase.Arriving;
        public ExosuitModel Model { get; } = new ExosuitModel();
        public Wreckable Wreck { get; private set; }
        public Transform FirstPersonCamera { get; private set; }
        public Transform ExitPoint { get; private set; }

        /// 1 = neuf, 0 = détruit (le dernier quart de Wreckable est le temps de l'incendie).
        public float Armour => Mathf.Clamp01((Wreck.Model.Health / Wreck.Model.Max - WreckModel.FireAt) / (1f - WreckModel.FireAt));

        // Posés à chaque image par ExosuitPilot.
        [NonSerialized] public Vector2 Move;
        [NonSerialized] public float AimYaw, AimPitch;
        [NonSerialized] public Ray AimRay;
        [NonSerialized] public bool FireHeld;

        CharacterController body;
        Animation motion;
        Transform torso, elbow, muzzle;
        Quaternion torsoRest, elbowRest;
        WeaponController weapon;
        WaveManager waves;
        TracerPool tracers;
        CannonFlash flash;
        float legsYaw, fall, clock, punchAt = -1f, goneAt = -1f;

        // ------------------------------------------------------------------ création

        public static Exosuit Create(GameObject model, Vector3 position, float yaw, WeaponController weapon, WaveManager waves)
        {
            var root = new GameObject("Exosuit");
            root.SetActive(false);
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var visual = model != null ? Instantiate(model) : Placeholder();
            visual.transform.SetParent(root.transform, false);
            var body = root.AddComponent<CharacterController>();
            body.radius = Radius;
            body.height = Height;
            body.center = new Vector3(0f, Height * 0.5f + body.skinWidth, 0f);
            body.stepOffset = 0.45f;
            var wreck = root.AddComponent<Wreckable>();
            wreck.maxHealth = StreakRules.Power.robotArmour / (1f - WreckModel.FireAt);
            wreck.burnSeconds = 3.5f;
            wreck.minFuse = 3.5f; // le pilote éjecté a le temps de s'écarter
            wreck.fuseJitter = 0f;
            var suit = root.AddComponent<Exosuit>();
            suit.weapon = weapon;
            suit.waves = waves;
            suit.legsYaw = suit.AimYaw = yaw;
            root.SetActive(true);
            return suit;
        }

        void Awake()
        {
            body = GetComponent<CharacterController>();
            Wreck = GetComponent<Wreckable>();
            Wreck.Exploding += () => { State = Phase.Off; goneAt = clock + 4f; if (motion != null) motion.Stop(); };
            torso = Node("Torso"); muzzle = Node("Muzzle_Gun");
            for (var t = muzzle; t != null && t != transform && elbow == null; t = t.parent) if (t.name.StartsWith("Elbow_")) elbow = t; // le bras qui porte le canon
            FirstPersonCamera = Node("Cam_FirstPerson"); ExitPoint = Node("Exit");
            if (muzzle == null) muzzle = transform;
            if (torso != null) torsoRest = torso.localRotation;
            if (elbow != null) elbowRest = elbow.localRotation;
            motion = GetComponentInChildren<Animation>();
            if (motion != null)
            {
                foreach (AnimationState s in motion)
                {
                    bool loops = s.name == "Idle" || s.name == "Walk" || s.name == "Run";
                    s.wrapMode = loops ? WrapMode.Loop : s.name == "Shutdown" ? WrapMode.ClampForever : WrapMode.Once;
                    s.layer = s.name == "Fire" || s.name == "Punch" ? 1 : s.name == "Shutdown" ? 2 : 0;
                }
            }
            ContactShadow.Create(transform, new Vector2(0.45f, 0.4f), new[] { new Vector2(0.73f, 0.05f), new Vector2(-0.73f, 0.05f) }, 0.6f, 0.8f, 1.5f);
            Play("Spawn", 0f);
        }

        Transform Node(string name)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        /// Endroit dégagé près du joueur : sol plat relié à lui à pied, place pour 2,8 m et ciel ouvert (il tombe de haut).
        public static bool TryFindLanding(Transform player, out Vector3 at)
        {
            foreach (float radius in new[] { 3f, 4f, 5f, 6.5f })
                for (int i = 0; i < 8; i++)
                {
                    int side = (i + 1) / 2 * (i % 2 == 0 ? 1 : -1); // devant d'abord, puis de part et d'autre
                    if (CanLand(player.position + Quaternion.Euler(0f, player.eulerAngles.y + side * 45f, 0f) * Vector3.forward * radius, player.position, out at)) return true;
                }
            at = default;
            return false;
        }

        static readonly Collider[] around = new Collider[16];

        static bool CanLand(Vector3 spot, Vector3 player, out Vector3 at)
        {
            at = default;
            if (!Physics.Raycast(spot + Vector3.up * 1.2f, Vector3.down, out var ground, 2.5f, ~0, QueryTriggerInteraction.Ignore) || ground.normal.y < 0.9f) return false;
            float r = Radius + 0.15f;
            var low = ground.point + Vector3.up * (r + 0.12f);
            var high = ground.point + Vector3.up * (Height - r + 0.1f);
            if (Physics.OverlapCapsuleNonAlloc(low, high, r, around, ~0, QueryTriggerInteraction.Ignore) > 0) return false;
            if (Physics.SphereCast(low, Radius, Vector3.up, out _, 9f, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (!NavMesh.SamplePosition(ground.point, out var here, 0.8f, NavMesh.AllAreas) || !NavMesh.SamplePosition(player, out var from, 2f, NavMesh.AllAreas)) return false;
            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(from.position, here.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) return false;
            float walk = 0f;
            for (int i = 1; i < path.corners.Length; i++) walk += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            at = ground.point;
            return walk < 12f;
        }

        // ------------------------------------------------------------------ vie du robot

        public void Occupy() { State = Phase.Piloted; clock = 0f; }

        /// Le pilote est sorti. Détruit : il brûle puis saute. Sinon il s'éteint et disparaît. Dans les deux cas il ne gêne plus personne.
        public void Release()
        {
            FireHeld = false;
            Move = Vector2.zero;
            punchAt = -1f;
            State = Phase.Off;
            body.enabled = false;
            Play("Shutdown", 0.15f);
            if (!Wreck.Model.Burning) goneAt = clock + 3f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            clock += dt;
            // La visée s'ajoute à la pose dans LateUpdate : on repart du repos, l'animation repasse entre les deux.
            if (torso != null) torso.localRotation = torsoRest;
            if (elbow != null) elbow.localRotation = elbowRest;

            if (goneAt >= 0f && clock >= goneAt) { Destroy(gameObject); return; }
            if (State == Phase.Arriving && clock >= ArrivalSeconds) { State = Phase.Ready; clock = 0f; AudioKit.Instance?.Play("melee"); Play("Idle", 0.2f); }
            if (State == Phase.Ready && (clock >= ExosuitModel.WaitSeconds || Wreck.Model.Burning)) Release();
            if (State != Phase.Piloted) return;

            Model.Tick(dt);
            Walk(dt);
            if (punchAt >= 0f && clock >= punchAt) { punchAt = -1f; LandPunch(); }
            if (FireHeld && Model.TryFire()) Fire();
        }

        void Walk(float dt)
        {
            var wish = Quaternion.Euler(0f, AimYaw, 0f) * new Vector3(Move.x, 0f, Move.y);
            if (wish.sqrMagnitude > 1f) wish.Normalize();
            bool backwards = Move.y < -0.1f;
            float facing = AimYaw;
            if (wish.sqrMagnitude > 0.01f)
            {
                var ahead = backwards ? -wish : wish; // recule sans se retourner
                float side = Mathf.DeltaAngle(AimYaw, Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg);
                facing = AimYaw + Mathf.Clamp(side, -TorsoReach, TorsoReach);
            }
            legsYaw = Mathf.MoveTowardsAngle(legsYaw, facing, 220f * dt);
            legsYaw = AimYaw + Mathf.Clamp(Mathf.DeltaAngle(AimYaw, legsYaw), -TorsoReach, TorsoReach);
            transform.rotation = Quaternion.Euler(0f, legsYaw, 0f);

            fall = body.isGrounded ? -2f : fall - 18f * dt;
            var from = transform.position;
            body.Move((wish * ExosuitModel.MoveSpeed + Vector3.up * fall) * dt);

            var moved = transform.position - from;
            moved.y = 0f;
            float speed = moved.magnitude / dt;
            if (speed < 0.3f) Play("Idle", 0.2f);
            else
            {
                bool run = speed > 2.2f;
                string clip = run ? "Run" : "Walk";
                if (motion != null && motion[clip] != null) motion[clip].speed = (backwards ? -1f : 1f) * speed / (run ? 3.4f : 1.27f);
                Play(clip, 0.2f);
            }
        }

        void LateUpdate()
        {
            if (State != Phase.Piloted || Time.deltaTime <= 0f) return;
            if (torso != null) torso.Rotate(Vector3.up, Mathf.DeltaAngle(legsYaw, AimYaw), Space.World);
            if (elbow != null) elbow.Rotate(Quaternion.Euler(0f, AimYaw, 0f) * Vector3.right, Mathf.Clamp(AimPitch, -PitchReach, PitchReach), Space.World);
        }

        void Play(string clip, float fade)
        {
            if (motion != null && motion[clip] != null) motion.CrossFade(clip, fade, PlayMode.StopSameLayer);
        }

        // ------------------------------------------------------------------ armes

        /// Cible au centre de l'écran, à portée et sans mur devant ; sert aussi au tir automatique, comme à pied.
        public bool Aim(out RaycastHit hit, out Vector3 point)
        {
            float skip = Mathf.Max(0f, Vector3.Dot(transform.position - AimRay.origin, AimRay.direction));
            var from = AimRay.origin + AimRay.direction * skip; // rien entre la caméra et le robot ne compte
            bool found = PlayerMount.Cast(transform, from, AimRay.direction, ExosuitModel.CannonRange, out hit, true);
            point = found ? hit.point : from + AimRay.direction * ExosuitModel.CannonRange;
            return found;
        }

        void Fire()
        {
            Aim(out _, out var target);
            if (motion != null && motion["Fire"] != null) { motion.Stop("Fire"); Play("Fire", 0.03f); }
            if (flash == null) flash = CannonFlash.Create(muzzle);
            flash.Flash();
            AudioKit.Instance?.Play("shot");
            if (tracers == null) tracers = FindAnyObjectByType<TracerPool>();

            // du torse à la bouche, puis de la bouche à la cible : le canon ne traverse aucun mur
            var chest = transform.position + Vector3.up * 1.9f;
            var direction = (target - muzzle.position).normalized;
            bool hitSomething = PlayerMount.Cast(transform, chest, (muzzle.position - chest).normalized, Vector3.Distance(chest, muzzle.position), out var hit, true)
                || PlayerMount.Cast(transform, muzzle.position, direction, ExosuitModel.CannonRange, out hit, true);
            if (tracers != null) tracers.Show(muzzle.position, hitSomething ? hit.point : muzzle.position + direction * ExosuitModel.CannonRange);
            if (!hitSomething) return;
            var drum = hit.collider.GetComponentInParent<ExplosiveBarrel>();
            if (drum != null) { drum.Explode(); return; }
            var wreck = hit.collider.GetComponentInParent<Wreckable>();
            if (wreck != null) { wreck.TakeDamage(Wreckable.ShotDamage * ExosuitModel.CannonVehicleMult); return; }
            var enemy = hit.collider.GetComponentInParent<EnemyHealth>();
            if (enemy == null || enemy.IsDead) return;
            var power = StreakRules.Power;
            float torso = GameContext.Instance.database.enemyCombatConfig.hitZones.torsoDamage; // tête, jambes et armure gardent leurs proportions
            var result = enemy.TakeHit(hit.point, StreakRules.Damage(enemy, power.cannonShare, power.cannonMin) / torso, muzzle.position);
            if (result.blocked) CalloutEvents.Raise("BLOQUÉ!");
            else if (result.valid && weapon != null) weapon.ReportVehicleHit(result.zone, result.killed, enemy);
        }

        public void Punch()
        {
            if (State != Phase.Piloted || !Model.TryPunch()) return;
            Play("Punch", 0.05f);
            punchAt = clock + PunchDelay;
        }

        void LandPunch()
        {
            AudioKit.Instance?.Play("melee");
            if (waves == null) return;
            var forward = Quaternion.Euler(0f, AimYaw, 0f) * Vector3.forward;
            var chest = transform.position + Vector3.up * 1.2f;
            foreach (var enemy in new List<EnemyHealth>(waves.Alive))
            {
                if (enemy == null || enemy.IsDead) continue;
                var to = enemy.transform.position + Vector3.up - chest;
                if (to.magnitude > ExosuitModel.PunchReach || Vector3.Dot(Vector3.ProjectOnPlane(to, Vector3.up).normalized, forward) < 0.5f) continue;
                if (PlayerMount.Cast(transform, chest, to.normalized, to.magnitude, out _)) continue; // derrière un mur
                enemy.ApplyDamage(StreakRules.Damage(enemy, StreakRules.Power.punchShare, StreakRules.Power.punchMin));
                if (weapon != null) weapon.ReportVehicleHit(HitZone.Torso, enemy.IsDead, enemy);
            }
        }

        /// Cubes portant les mêmes noms que le modèle, pour les tests et si le modèle manque.
        static GameObject Placeholder()
        {
            var visual = new GameObject("ExosuitPlaceholder");
            Transform Part(string name, Transform parent, Vector3 at, Vector3 size)
            {
                var node = new GameObject(name).transform;
                node.SetParent(parent, false);
                node.localPosition = at;
                if (size == Vector3.zero) return node;
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                DestroyImmediate(cube.GetComponent<Collider>());
                cube.transform.SetParent(node, false);
                cube.transform.localScale = size;
                return node;
            }
            var rig = Part("Rig", visual.transform, Vector3.zero, Vector3.zero);
            Part("Exit", rig, new Vector3(-1.5f, 0f, 0f), Vector3.zero);
            var hips = Part("Hips", rig, new Vector3(0f, 1.3f, 0f), new Vector3(0.6f, 0.3f, 0.4f));
            Part("Thigh_L", hips, new Vector3(-0.35f, -0.65f, 0f), new Vector3(0.3f, 1.2f, 0.35f));
            Part("Thigh_R", hips, new Vector3(0.35f, -0.65f, 0f), new Vector3(0.3f, 1.2f, 0.35f));
            var chest = Part("Torso", hips, new Vector3(0f, 0.8f, 0f), new Vector3(1.1f, 1.1f, 0.9f));
            Part("Cam_FirstPerson", chest, new Vector3(0f, 0.3f, 0.5f), Vector3.zero);
            var arm = Part("Elbow_L", chest, new Vector3(-0.75f, -0.1f, 0.2f), new Vector3(0.25f, 0.25f, 0.8f));
            Part("Muzzle_Gun", arm, new Vector3(0f, 0f, 0.9f), Vector3.zero);
            return visual;
        }
    }
}
