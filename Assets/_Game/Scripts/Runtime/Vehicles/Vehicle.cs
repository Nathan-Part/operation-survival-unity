using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Runtime
{
    public enum VehicleKind { Car, Helicopter }

    public struct VehicleInput
    {
        public float forward, turn, lift; // -1..1
        public bool handbrake;
    }

    /// Véhicule posé sur la carte. Repère : avant = +Z, origine au sol, au centre.
    /// Les modèles (CarModel, HelicopterModel) décident du mouvement ; ici on l'applique au Rigidbody.
    /// Nœuds attendus dans le modèle : Body, Wheel_FL/FR/RL/RR, SteeringWheel, Rotor_Main, Rotor_Tail,
    /// Seat_Driver ou Seat_Pilot, Exit_L, Exit_R, Cam_FirstPerson, Light_HeadL/R, Muzzle_Gun, Muzzle_RocketL/R.
    [RequireComponent(typeof(Rigidbody))]
    public class Vehicle : MonoBehaviour
    {
        public VehicleKind kind;
        public string displayName;
        public Bounds area = new Bounds(Vector3.zero, Vector3.one * 400f); // limites de la carte ; haut = plafond de vol

        /// Véhicule conduit par le joueur, ou null.
        public static Vehicle Occupied { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Occupied = null;

        public CarModel Car { get; private set; }
        public HelicopterModel Heli { get; private set; }
        public HelicopterWeapons Weapons { get; private set; }
        public Rigidbody Body { get; private set; }
        public Wreckable Wreck { get; private set; }
        public Transform Seat { get; private set; }
        public Transform FirstPersonCamera { get; private set; }
        public Transform ExitLeft { get; private set; }
        public Transform ExitRight { get; private set; }
        public Collider[] Colliders { get; private set; }

        [NonSerialized] public VehicleInput Input;

        public bool Landed { get; private set; } = true;
        public bool Burning => Wreck.Model.Burning && !Wreck.Exploded;
        /// Hélicoptère détruit en vol : plus de commandes, il tombe et explose au sol.
        public bool Falling { get; private set; }
        public float HeightAboveGround { get; private set; }
        public Vector3 HomePosition => homePosition;

        const float WreckSeconds = 20f; // la carcasse disparaît ensuite : elle ne bouche jamais un passage pour de bon
        float wreckGone, fallSpeed, commanded, nextShock;
        bool respawnDue;
        /// Posé à un endroit que les ennemis peuvent atteindre : on peut y descendre et refaire le plein.
        public bool OnReachableGround { get; private set; } = true;
        public bool Flying => kind == VehicleKind.Helicopter && !Landed;
        public float SpeedKmh => Body != null ? Vector3.ProjectOnPlane(Body.linearVelocity, Vector3.up).magnitude * 3.6f : 0f;

        /// Percute un ennemi : cible, tué.
        public event Action<EnemyHealth, bool> Rammed;
        /// Choc contre un ennemi, de 0 à 1 : bruit et secousse.
        public event Action<float> Bumped;

        Transform[] wheels, frontWheels;
        Quaternion[] wheelRest;
        Transform steeringWheel, rotorMain, rotorTail;
        Quaternion steeringRest;
        Light[] headlights = new Light[0];
        Light[] glows = new Light[0];
        AudioSource engine;
        NavMeshObstacle obstacle;
        float wheelbase = 2.7f, track = 1.6f, wheelRadius = 0.36f, wheelSpin, bodyHalfLength = 2f;
        float yaw, pitch, roll;
        Vector3 homePosition;
        float homeYaw;
        bool parked = true, wasLanded = true;
        float volume = 1f;
        readonly Dictionary<EnemyHealth, float> ramAgain = new Dictionary<EnemyHealth, float>();
        readonly HashSet<Collider> ignored = new HashSet<Collider>();
        static readonly Collider[] near = new Collider[128];

        void Awake()
        {
            Body = GetComponent<Rigidbody>();
            Body.constraints = RigidbodyConstraints.FreezeRotation;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            Body.useGravity = false;
            Body.mass = 1500f;
            Colliders = GetComponentsInChildren<Collider>();
            Wreck = GetComponent<Wreckable>();
            if (Wreck == null) Wreck = gameObject.AddComponent<Wreckable>();
            Wreck.HoldBlast = MustFallFirst;
            Wreck.Exploding += OnExploding;
            var slippery = new PhysicsMaterial("Vehicle") { dynamicFriction = 0f, staticFriction = 0f, frictionCombine = PhysicsMaterialCombine.Minimum };
            var extent = new Bounds(transform.position, Vector3.zero);
            foreach (var c in Colliders) { c.sharedMaterial = slippery; extent.Encapsulate(c.bounds); }

            Seat = Node("Seat_Driver") ?? Node("Seat_Pilot") ?? transform;
            FirstPersonCamera = Node("Cam_FirstPerson");
            ExitLeft = Node("Exit_L");
            ExitRight = Node("Exit_R");
            steeringWheel = Node("SteeringWheel");
            if (steeringWheel != null) steeringRest = steeringWheel.localRotation;
            rotorMain = Node("Rotor_Main");
            rotorTail = Node("Rotor_Tail");

            wheels = Array.FindAll(new[] { Node("Wheel_FL"), Node("Wheel_FR"), Node("Wheel_RL"), Node("Wheel_RR") }, w => w != null);
            wheelRest = Array.ConvertAll(wheels, w => w.localRotation);
            frontWheels = Array.FindAll(wheels, w => Local(w).z > 0f);
            if (wheels.Length == 4)
            {
                wheelbase = Mathf.Abs(Local(wheels[0]).z - Local(wheels[2]).z);
                track = Mathf.Abs(Local(wheels[0]).x - Local(wheels[1]).x);
                wheelRadius = Mathf.Max(0.2f, Local(wheels[0]).y);
            }
            foreach (var c in GetComponentsInChildren<BoxCollider>())
                bodyHalfLength = Mathf.Max(bodyHalfLength, Mathf.Abs(c.center.z) + c.size.z * 0.5f);

            yaw = homeYaw = transform.eulerAngles.y;
            homePosition = transform.position;
            if (kind == VehicleKind.Car)
            {
                Car = new CarModel(wheelbase);
                BuildHeadlights();
                BuildGlows();
                ContactShadow.Create(transform, new Vector2(1.25f, 2.6f), Array.ConvertAll(wheels, w => new Vector2(Local(w).x, Local(w).z)), 0.7f, 0.85f, 1.5f);
            }
            else
            {
                Heli = new HelicopterModel();
                Weapons = gameObject.AddComponent<HelicopterWeapons>();
                BuildGlows();
                ContactShadow.Create(transform, new Vector2(0.95f, 3.4f), new[] { new Vector2(1.42f, 1.6f), new Vector2(1.42f, 0f), new Vector2(1.42f, -1.4f), new Vector2(-1.42f, 1.6f), new Vector2(-1.42f, 0f), new Vector2(-1.42f, -1.4f) }, 0.75f, 0.7f, 5f);
                Weapons.Init(this, Node("Muzzle_Gun"), Node("Muzzle_RocketL"), Node("Muzzle_RocketR"));
            }
            BuildEngineSound();

            obstacle = gameObject.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = new Vector3(0f, 1f, 0f);
            obstacle.size = new Vector3(BodyWidth(), 2f, bodyHalfLength * 2f);
            if (kind == VehicleKind.Helicopter) // la cabine seulement : on passe sous la poutre de queue
            {
                float nose = 1f;
                foreach (var c in GetComponentsInChildren<BoxCollider>()) nose = Mathf.Max(nose, c.center.z + c.size.z * 0.5f);
                float back = -bodyHalfLength * 0.35f;
                obstacle.center = new Vector3(0f, 1f, (nose + back) * 0.5f);
                obstacle.size = new Vector3(BodyWidth(), 2f, nose - back);
            }
            obstacle.carving = true; // garé, les ennemis le contournent
            Park();
        }

        void OnDestroy() { if (Occupied == this) Occupied = null; }

        Vector3 Local(Transform t) => transform.InverseTransformPoint(t.position);

        float BodyWidth()
        {
            float w = 1f;
            foreach (var c in GetComponentsInChildren<BoxCollider>()) w = Mathf.Max(w, Mathf.Min(c.size.x, 2.4f));
            return w;
        }

        public Transform Node(string name)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        public bool Owns(Component c) => c != null && c.transform.IsChildOf(transform);

        // ------------------------------------------------------------------ occupation

        public void Occupy(float soundVolume)
        {
            Occupied = this;
            volume = soundVolume;
            Input = default;
            commanded = 0f;
            parked = false;
            Body.isKinematic = false;
            obstacle.carving = false; // un trou qui bouge fait sans cesse recalculer les chemins
            foreach (var l in headlights) l.enabled = true;
        }

        /// Le conducteur est sorti : la voiture s'arrête, l'hélicoptère se pose tout seul.
        public void Vacate()
        {
            if (Occupied == this) Occupied = null;
            ClearGlass(false);
            Input = default;
            foreach (var l in headlights) l.enabled = false;
            if (Weapons != null) Weapons.Cease();
            if (kind == VehicleKind.Car) { Car.Stop(); Park(); }
        }

        static readonly int GlassColor = Shader.PropertyToID("baseColorFactor");
        bool glassClear;

        /// Vue cockpit : les vitres fumées, belles de dehors, cachaient presque tout de dedans.
        public void ClearGlass(bool clear)
        {
            if (glassClear == clear) return;
            glassClear = clear;
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
            {
                var materials = r.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] == null || !materials[i].name.StartsWith("glass") || !materials[i].HasProperty(GlassColor)) continue;
                    MaterialPropertyBlock block = null;
                    if (clear)
                    {
                        var tint = materials[i].GetColor(GlassColor);
                        tint.a = Mathf.Min(tint.a, 0.18f);
                        block = new MaterialPropertyBlock();
                        block.SetColor(GlassColor, tint);
                    }
                    r.SetPropertyBlock(block, i);
                }
            }
        }

        void Park()
        {
            parked = true;
            if (!Body.isKinematic) { Body.linearVelocity = Vector3.zero; Body.angularVelocity = Vector3.zero; }
            Body.isKinematic = true;
            obstacle.carving = !Wreck.Exploded; // une carcasse gêne sans couper les chemins des ennemis
        }

        /// Retour au point de départ : coincé hors d'atteinte ou tombé hors de la carte.
        public void Recall()
        {
            yaw = homeYaw; pitch = roll = 0f;
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Body.position = homePosition; Body.rotation = turn;
            transform.SetPositionAndRotation(homePosition, turn);
            if (!Body.isKinematic) Body.linearVelocity = Vector3.zero;
            Car?.Stop();
            Heli?.Refuel();
            Landed = wasLanded = true;
            OnReachableGround = true;
            Falling = false;
            commanded = 0f;
        }

        // ------------------------------------------------------------------ destruction

        bool MustFallFirst()
        {
            if (kind != VehicleKind.Helicopter || Landed) return false;
            if (!Falling) { Falling = true; fallSpeed = 0f; if (Weapons != null) Weapons.Cease(); }
            return true;
        }

        /// VehicleDriver, abonné juste après, sort le conducteur avant le souffle.
        void OnExploding()
        {
            Falling = false;
            Landed = wasLanded = true;
            if (Occupied == this) Vacate();
            Park();
            foreach (var l in headlights) l.enabled = false;
            foreach (var l in glows) l.enabled = false;
            wreckGone = Time.time + WreckSeconds;
            sinking = kind == VehicleKind.Helicopter;
            sinkSpeed = 0f;
        }

        void ShowBody(bool on)
        {
            foreach (var r in GetComponentsInChildren<MeshRenderer>(true)) r.enabled = on;
            foreach (var c in Colliders) c.enabled = on;
            obstacle.enabled = on;
            foreach (var l in glows) l.enabled = on;
            if (!on) Wreck.HideSmoke();
        }

        /// Nouvelle vague : un engin neuf revient au départ, dès que la place est libre.
        public void OnWaveStarted() { if (Wreck.Exploded) respawnDue = true; }

        void TickWreck()
        {
            if (!Wreck.Exploded) return;
            if (respawnDue && HomeIsFree())
            {
                respawnDue = false;
                ShowBody(true);
                Wreck.Restore();
                Recall();
                Park();
            }
            else if (Colliders[0].enabled && Time.time >= wreckGone) ShowBody(false);
            else if (sinking) Sink();
        }

        bool sinking;
        float sinkSpeed;

        /// Accrochée à une antenne ou à un toit étroit, la carcasse finit sa chute au lieu de rester suspendue.
        void Sink()
        {
            var at = transform.position;
            float floor = Ground(at + Vector3.up * 0.6f, 60f, out float y) ? y : at.y - 10f;
            sinkSpeed += 12f * Time.deltaTime;
            at.y = Mathf.MoveTowards(at.y, floor, sinkSpeed * Time.deltaTime);
            transform.position = at;
            if (Mathf.Abs(at.y - floor) < 0.02f) sinking = false;
            else if (at.y < homePosition.y - 40f) { sinking = false; ShowBody(false); } // tombée hors de la carte
        }

        bool HomeIsFree()
        {
            var turn = Quaternion.Euler(0f, homeYaw, 0f);
            foreach (var c in Colliders)
            {
                if (!(c is BoxCollider box)) continue;
                int count = Physics.OverlapBoxNonAlloc(homePosition + turn * (box.center + Vector3.up * 0.05f), box.size * 0.49f, near, turn, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                    if (!Owns(near[i]) && !(near[i] is MeshCollider)) return false; // le décor était déjà là ; joueur, ennemis et engins, non
            }
            return true;
        }

        /// Vitesse perdue d'un coup contre un obstacle.
        void Shock(float real)
        {
            float lost = Mathf.Abs(commanded) - Mathf.Abs(real);
            if (lost <= VehicleRules.SafeShock || Time.time < nextShock) return;
            nextShock = Time.time + 0.5f;
            Wreck.TakeDamage(VehicleRules.ShockDamage(lost));
        }

        // ------------------------------------------------------------------ mouvement

        void FixedUpdate()
        {
            if (parked) return;
            float dt = Time.fixedDeltaTime;
            if (transform.position.y < area.min.y - 5f) { Recall(); return; }
            MeetEnemies();
            if (kind == VehicleKind.Car) StepCar(dt); else StepHelicopter(dt);
        }

        Vector3 Heading => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

        void StepCar(float dt)
        {
            var velocity = Body.linearVelocity;
            float real = Vector3.Dot(velocity, Heading);
            Shock(real);
            if (Mathf.Abs(real) < Mathf.Abs(Car.Speed) - 1.5f) Car.HitObstacle(real);
            Car.Step(dt, Input.forward, Input.turn, Input.handbrake);
            yaw += Car.YawRate * dt;

            float front = 0f, rear = 0f, left = 0f, right = 0f;
            int hits = 0;
            var flat = Quaternion.Euler(0f, yaw, 0f);
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -0.5f : 0.5f) * track, z = (i < 2 ? 0.5f : -0.5f) * wheelbase;
                var above = Body.position + flat * new Vector3(x, 0f, z) + Vector3.up * 0.8f;
                if (!Ground(above, 1.6f, out float y)) continue;
                hits++;
                if (i < 2) front += y; else rear += y;
                if (i % 2 == 0) left += y; else right += y;
            }
            float up = velocity.y;
            if (hits == 4)
            {
                float height = (front + rear) * 0.25f;
                up = Mathf.Clamp((height - Body.position.y) * 12f, -8f, 6f);
                float k = 1f - Mathf.Exp(-10f * dt);
                pitch = Mathf.Lerp(pitch, -Mathf.Atan2((front - rear) * 0.5f, wheelbase) * Mathf.Rad2Deg, k);
                roll = Mathf.Lerp(roll, Mathf.Atan2((right - left) * 0.5f, track) * Mathf.Rad2Deg, k);
            }
            else up -= 20f * dt;

            var move = VehicleRules.KeepInside(Body.position, Heading * Car.Speed, area);
            commanded = Vector3.Dot(move, Quaternion.Euler(0f, yaw, 0f) * Vector3.forward);
            move.y = up;
            Body.linearVelocity = move;
            Body.MoveRotation(Quaternion.Euler(pitch, yaw, roll));
        }

        void StepHelicopter(float dt)
        {
            float gap = 50f;
            for (int i = -1; i <= 1; i++)
                if (Ground(Body.position + Heading * (i * bodyHalfLength * 0.3f) + Vector3.up * 0.6f, 50f, out float y)) gap = Mathf.Min(gap, Body.position.y - y);
            HeightAboveGround = Mathf.Max(0f, gap);
            if (Falling)
            {
                bool stopped = fallSpeed > 5f && Body.linearVelocity.y > -1f; // posé sur un toit, une caisse…
                fallSpeed = Mathf.Min(18f, fallSpeed + 9f * dt);
                if (gap < 0.5f || stopped) { Landed = wasLanded = true; return; } // Wreckable explose à sa prochaine image
                yaw += 150f * dt;
                roll = Mathf.Lerp(roll, 18f, dt);
                Body.linearVelocity = VehicleRules.KeepInside(Body.position, new Vector3(Body.linearVelocity.x * 0.99f, -fallSpeed, Body.linearVelocity.z * 0.99f), area);
                Body.MoveRotation(Quaternion.Euler(pitch, yaw, roll));
                return;
            }
            Landed = gap < 0.12f && Heli.Climb <= 0.01f;
            if (Landed != wasLanded)
            {
                wasLanded = Landed;
                if (Landed) OnReachableGround = CanBeReached(Body.position);
            }

            if (!Landed)
            {
                float real = Vector3.Dot(Body.linearVelocity, Heading);
                Shock(real);
                if (Mathf.Abs(real) < Mathf.Abs(Heli.Forward) - 2f) Heli.HitObstacle(real);
            }
            Heli.Step(dt, Input.forward, Input.turn, Input.lift, Landed, OnReachableGround, Occupied == this);
            yaw += Heli.Turn * dt;

            var velocity = Heading * Heli.Forward;
            velocity.y = Mathf.Max(Heli.Climb, -(gap * 3f + 0.25f)); // atterrissage amorti
            if (Landed && Heli.Climb <= 0f) velocity.y = 0f;
            Body.linearVelocity = VehicleRules.KeepInside(Body.position, velocity, area);
            commanded = Vector3.Dot(Body.linearVelocity, Quaternion.Euler(0f, yaw, 0f) * Vector3.forward);
            float k = 1f - Mathf.Exp(-6f * dt);
            pitch = Mathf.Lerp(pitch, Landed ? 0f : Heli.Pitch, k);
            roll = Mathf.Lerp(roll, Landed ? 0f : Heli.Roll, k);
            Body.MoveRotation(Quaternion.Euler(pitch, yaw, roll));

            if (Occupied != this && Landed && Heli.Rotor <= 0f) Park();
        }

        /// Hauteur du sol sous un point, sans compter les véhicules, les ennemis ni le joueur.
        bool Ground(Vector3 from, float distance, out float y)
        {
            bool found = Cast(from, Vector3.down, distance, out var hit);
            y = hit.point.y;
            return found;
        }

        /// Premier obstacle du décor sur un rayon : ignore ce véhicule, les ennemis et le joueur.
        public bool Cast(Vector3 from, Vector3 direction, float distance, out RaycastHit nearest, bool hitEnemies = false) =>
            PlayerMount.Cast(transform, from, direction, distance, out nearest, hitEnemies);

        bool CanBeReached(Vector3 point)
        {
            if (!NavMesh.SamplePosition(point, out var here, 3f, NavMesh.AllAreas)) return false;
            if (!NavMesh.SamplePosition(homePosition, out var home, 8f, NavMesh.AllAreas)) return true;
            var path = new NavMeshPath();
            return NavMesh.CalculatePath(home.position, here.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
        }

        /// Les ennemis ne bloquent pas l'engin (ce sont des capsules sans masse) ; la voiture blesse ceux qu'elle percute.
        void MeetEnemies()
        {
            var velocity = Body.linearVelocity;
            float reach = 0.6f + velocity.magnitude * 0.08f;
            var half = new Vector3(BodyHalfWidth + reach, 2f, bodyHalfLength + reach);
            int count = Physics.OverlapBoxNonAlloc(Body.position + Vector3.up, half, near, Quaternion.Euler(0f, yaw, 0f), ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var enemy = near[i].GetComponentInParent<EnemyHealth>();
                if (enemy == null) continue;
                if (ignored.Add(near[i])) foreach (var mine in Colliders) Physics.IgnoreCollision(mine, near[i]);
                if (kind != VehicleKind.Car || enemy.IsDead || Occupied != this) continue;
                var to = enemy.transform.position - Body.position;
                var side = Quaternion.Inverse(Quaternion.Euler(0f, yaw, 0f)) * to;
                if (Mathf.Abs(side.x) > BodyHalfWidth + 0.45f || Mathf.Abs(side.z) > bodyHalfLength + 0.6f || Mathf.Abs(side.y) > 1.8f) continue;
                Ram(enemy, to, side);
                if (!enemy.IsDead) PushAside(enemy);
            }
        }

        void Ram(EnemyHealth enemy, Vector3 to, Vector3 side)
        {
            int damage = VehicleRules.RamDamage(Car.Speed);
            if (damage == 0 || !VehicleRules.IsInTheWay(to, Heading * Car.Speed)) return;
            if (ramAgain.TryGetValue(enemy, out float at) && Time.time < at) return;
            ramAgain[enemy] = Time.time + VehicleRules.RamCooldown;
            enemy.ApplyDamage(damage);
            float weight = ImpactRules.Weight(enemy.Data != null ? enemy.Data.scale : 1f), speed = Car.Speed, way = Mathf.Sign(speed);
            float offset = side.x * way / BodyHalfWidth; // droite du sens de marche
            EnemyThrow.On(enemy).Launch(ImpactRules.Launch(Heading * way, speed, offset, weight, !enemy.IsDead),
                ImpactRules.DownSeconds(speed), weight, transform, area);
            Car.LoseSpeed(ImpactRules.SpeedLost(weight));
            Rammed?.Invoke(enemy, enemy.IsDead);
            Bumped?.Invoke(ImpactRules.Force(speed, weight));
        }

        readonly Dictionary<EnemyHealth, float> pushSide = new Dictionary<EnemyHealth, float>();

        /// Un vivant n'est jamais traversé : gardé devant le capot et écarté vers le côté le plus proche (l'autre si un mur bloque).
        void PushAside(EnemyHealth enemy)
        {
            var thrown = EnemyThrow.On(enemy);
            if (thrown.Phase == ThrowPhase.Air) return;
            var agent = enemy.GetComponent<NavMeshAgent>();
            bool walks = agent != null && agent.enabled;
            var flat = Quaternion.Euler(0f, yaw, 0f);
            var to = (walks ? agent.nextPosition : enemy.transform.position) - Body.position;
            float speed = Mathf.Abs(Car.Speed);
            bool rolling = speed > 0.3f && VehicleRules.IsInTheWay(to, Heading * Car.Speed);
            if (!rolling && !thrown.IsDown) return; // il peut frapper la portière d'une voiture arrêtée
            var side = Quaternion.Inverse(flat) * to;
            float aside = BodyHalfWidth + 0.45f - Mathf.Abs(side.x), ahead = bodyHalfLength + 0.45f - Mathf.Abs(side.z);
            if (aside <= 0f || ahead <= 0f) return;

            if (rolling) Car.LimitSpeed(ImpactRules.PushSpeed(ImpactRules.Weight(enemy.Data != null ? enemy.Data.scale : 1f)));
            float dt = Time.fixedDeltaTime, own = walks ? agent.velocity.magnitude : 0f;
            if (!pushSide.TryGetValue(enemy, out float way) || way * side.x < -0.3f) pushSide[enemy] = way = side.x < 0f ? -1f : 1f;
            var push = Vector3.right * (way * Mathf.Min((Mathf.Max(3f, speed * 0.5f) + own) * dt, aside));
            if (rolling && ahead < 1.2f) push.z = Mathf.Sign(Car.Speed) * Mathf.Min((speed + 2f + own) * dt, ahead);
            var done = Quaternion.Inverse(flat) * thrown.Shift(flat * push);
            if (done.x * way < Mathf.Abs(push.x) * 0.2f) pushSide[enemy] = -way;
        }

        float BodyHalfWidth => obstacle.size.x * 0.5f;

        // ------------------------------------------------------------------ vu par les ennemis

        /// En vol, un tireur voit et vise plus loin : 9 m de portée au sol deviennent 30 m. Le joueur reste menacé.
        public const float AirborneThreat = 0.3f;
        public static float PerceivedDistance(float distance, bool melee) =>
            !melee && Occupied != null && Occupied.Flying ? distance * AirborneThreat : distance;

        /// Point du sol où aller chercher le joueur : sous l'appareil quand il vole, sinon sa position.
        public static Vector3 ChasePoint(Vector3 player)
        {
            if (Occupied == null || !Occupied.Flying) return player;
            if (Occupied.Ground(player, 60f, out float y)) player.y = y;
            return NavMesh.SamplePosition(player, out var hit, 12f, NavMesh.AllAreas) ? hit.position : player;
        }

        /// Un rayon arrêté par la carrosserie ou par une autre monture a bien atteint le joueur.
        public static bool ShieldsPlayer(Transform hit) => PlayerMount.Carrier != null && hit.IsChildOf(PlayerMount.Carrier);

        // ------------------------------------------------------------------ images et sons

        void BuildHeadlights()
        {
            var list = new List<Light>();
            foreach (string name in new[] { "Light_HeadL", "Light_HeadR" })
            {
                var node = Node(name);
                if (node == null) continue;
                var light = new GameObject("Beam").AddComponent<Light>();
                light.transform.SetParent(node, false);
                light.transform.rotation = transform.rotation * Quaternion.Euler(9f, 0f, 0f);
                light.type = LightType.Spot;
                light.range = 34f; light.spotAngle = 58f; light.innerSpotAngle = 22f; light.intensity = 150f;
                light.color = new Color(0.86f, 0.93f, 1f);
                light.shadows = LightShadows.None;
                light.enabled = false;
                list.Add(light);
            }
            headlights = list.ToArray();
        }

        /// Lueur des feux au sol : petits faisceaux sans ombre, tournés vers l'extérieur pour ne pas éclairer l'habitacle. Éteints sur l'épave.
        void BuildGlows()
        {
            var list = new List<Light>();
            foreach (var (name, color, power) in new[]
            {
                ("Light_Rear", new Color(1f, 0.20f, 0.03f), 14f),
                ("Light_SideL", new Color(1f, 0.38f, 0.06f), 8f),
                ("Light_SideR", new Color(1f, 0.38f, 0.06f), 8f),
                ("Light_Belly", new Color(1f, 0.30f, 0.05f), 7f) // ventre de l'hélicoptère
            })
            {
                var node = Node(name);
                if (node == null) continue;
                var light = new GameObject("Glow").AddComponent<Light>();
                light.transform.SetParent(node, false);
                var at = Local(node);
                var outward = name == "Light_Belly" ? Vector3.zero : name == "Light_Rear" ? Vector3.back : new Vector3(Mathf.Sign(at.x), 0f, 0f);
                light.transform.position = node.position + transform.TransformDirection(outward) * 0.12f;
                light.transform.rotation = transform.rotation * Quaternion.LookRotation(outward + Vector3.down * 1.3f, outward == Vector3.zero ? Vector3.forward : Vector3.up);
                light.type = LightType.Spot;
                light.spotAngle = 105f; light.innerSpotAngle = 30f;
                light.range = 4f; light.intensity = power; light.color = color;
                light.shadows = LightShadows.None;
                list.Add(light);
            }
            glows = list.ToArray();
        }

        /// Un bruit très court joué en boucle fait un moteur ou des pales : pas de nouveau fichier son.
        void BuildEngineSound()
        {
            engine = gameObject.AddComponent<AudioSource>();
            engine.clip = kind == VehicleKind.Car
                ? ProceduralAudio.Tone(70f, 0.035f, ProceduralAudio.Waveform.Sawtooth, 0.5f, 45f)
                : ProceduralAudio.Noise(0.09f, 1f, 900f);
            engine.loop = true;
            engine.playOnAwake = false;
            engine.spatialBlend = 0.6f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            float rate = kind == VehicleKind.Car ? Mathf.Abs(Car.Speed) / CarModel.MaxSpeed : Heli.Rotor;
            bool running = dt > 0f && !Wreck.Exploded && (kind == VehicleKind.Car ? Occupied == this : Heli.Rotor > 0.01f);
            if (running != engine.isPlaying) { if (running) engine.Play(); else engine.Pause(); }
            if (running)
            {
                engine.volume = volume * (kind == VehicleKind.Car ? 0.1f + 0.12f * rate : 0.4f * rate);
                engine.pitch = kind == VehicleKind.Car ? 0.7f + rate * 1.3f : 0.4f + rate * 0.6f;
            }
            TickWreck();
            if (parked) return;

            if (kind == VehicleKind.Car)
            {
                wheelSpin = Mathf.Repeat(wheelSpin + Car.Speed / wheelRadius * Mathf.Rad2Deg * dt, 360f);
                for (int i = 0; i < wheels.Length; i++)
                {
                    var spin = Quaternion.AngleAxis(wheelSpin, AxisFor(wheels[i], Vector3.right));
                    var steer = Array.IndexOf(frontWheels, wheels[i]) >= 0 ? Quaternion.AngleAxis(Car.Steer, AxisFor(wheels[i], Vector3.up)) : Quaternion.identity;
                    wheels[i].localRotation = steer * spin * wheelRest[i];
                }
                if (steeringWheel != null)
                    steeringWheel.localRotation = Quaternion.AngleAxis(Car.Steer * 5f, AxisFor(steeringWheel, new Vector3(0f, 0.42f, -0.9f))) * steeringRest; // axe de la colonne, vers le conducteur
            }
            else
            {
                if (rotorMain != null) rotorMain.Rotate(transform.up, Heli.Rotor * 1300f * dt, Space.World);
                if (rotorTail != null) rotorTail.Rotate(transform.right, Heli.Rotor * 1900f * dt, Space.World);
            }
        }

        /// Axe du véhicule exprimé dans le repère du parent du nœud (l'import peut tourner ce repère).
        Vector3 AxisFor(Transform node, Vector3 vehicleAxis) =>
            node.parent.InverseTransformDirection(transform.TransformDirection(vehicleAxis)).normalized;
    }
}
