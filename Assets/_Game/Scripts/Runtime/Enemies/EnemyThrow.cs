using UnityEngine;
using UnityEngine.AI;

namespace Game.Runtime
{
    public enum ThrowPhase { None, Shove, Air, Slide, Lying, Rising }

    /// Ennemi percuté : vol, glissade, chute au sol, puis il se relève s'il est vivant. Pas de ragdoll : une trajectoire
    /// calculée, arrêtée par le décor, avec le clip de mort existant (rejoué à l'envers pour se relever).
    /// Ajouté au premier choc seulement. Les points et le butin restent l'affaire d'EnemyHealth.Died.
    public class EnemyThrow : MonoBehaviour
    {
        public const float RiseSeconds = 0.9f;
        const float Radius = 0.25f, SettleSeconds = 2.5f, MaxAir = 3f;

        EnemyHealth health;
        EnemyController controller;
        NavMeshAgent agent;
        CapsuleCollider capsule;
        Transform visual, head;
        Vector3 visualRest, capsuleCenter;
        float scale = 1f;

        Transform striker;
        Bounds area;
        Vector3 velocity, safe, spinAxis;
        float phaseUntil, airTime, airTotal, downSeconds, angle, turn, yawSpin;
        bool bounced;

        public ThrowPhase Phase { get; private set; }
        public Vector3 Velocity => velocity;
        /// Compte les projections : l'animation repart même si l'ennemi est repris en plein relevé.
        public int Count { get; private set; }
        /// Ni déplacement, ni attaque : en l'air, au sol ou en train de se relever.
        public bool IsDown => Phase >= ThrowPhase.Air;

        public static EnemyThrow On(EnemyHealth enemy)
        {
            var self = enemy.GetComponent<EnemyThrow>();
            if (self != null) return self;
            self = enemy.gameObject.AddComponent<EnemyThrow>();
            self.Bind(enemy);
            return self;
        }

        void Bind(EnemyHealth enemy)
        {
            health = enemy;
            controller = GetComponent<EnemyController>();
            agent = GetComponent<NavMeshAgent>();
            if (controller != null) controller.SetProne(false);
            if (controller != null) controller.SetPosture(1f); // tireur à genou : on retient la hauteur debout
            capsule = GetComponent<CapsuleCollider>();
            if (capsule != null) capsuleCenter = capsule.center;
            if (enemy.Data != null && enemy.Data.scale > 0f) scale = enemy.Data.scale;
            var driver = GetComponentInChildren<AnimationDriver>();
            visual = driver != null ? driver.transform : null;
            if (visual != null)
            {
                visualRest = visual.localPosition;
                foreach (var t in visual.GetComponentsInChildren<Transform>())
                    if (t.name == "Head" || t.name == "mixamorig:Head") { head = t; break; }
            }
            safe = transform.position;
            if (controller != null) controller.Thrown = this;
        }

        /// by : l'engin, ignoré par les tests d'obstacles. inside : zone à ne pas quitter.
        public void Launch(Vector3 speed, float seconds, float weight, Transform by, Bounds inside) => Begin(false, speed, seconds, weight, by, inside);

        /// Soufflé par une explosion, pas percuté.
        public bool ByBlast { get; private set; }

        void Begin(bool blast, Vector3 speed, float seconds, float weight, Transform by, Bounds inside)
        {
            ByBlast = blast;
            if (controller != null) { controller.SetProne(false); controller.SetPosture(1f); } // couché ou à genou : de nouveau à sa taille
            striker = by; area = inside; velocity = speed; downSeconds = seconds;
            Count++;
            faceBlast = false;
            bool heavy = ImpactRules.IsHeavy(weight);
            if (heavy && !health.IsDead) // il encaisse debout
            {
                if (controller != null) controller.Stagger(0.4f);
                Phase = ThrowPhase.Shove;
                return;
            }
            if (agent != null && agent.enabled) { if (agent.isOnNavMesh) safe = agent.nextPosition; agent.enabled = false; }
            var flat = new Vector3(speed.x, 0f, speed.z);
            airTime = 0f; bounced = false; angle = 0f;
            airTotal = Mathf.Max(0.1f, 2f * speed.y / ImpactRules.Gravity);
            spinAxis = flat.sqrMagnitude > 0.01f ? transform.InverseTransformDirection(Vector3.Cross(Vector3.up, flat.normalized)) : Vector3.right;
            turn = heavy ? 0f : flat.magnitude > 11f ? -360f : -35f; // fauché : les jambes partent devant, la tête en arrière
            yawSpin = heavy ? 0f : Mathf.Clamp(Vector3.Dot(flat, transform.right) * 12f, -160f, 160f);
            var animator = GetComponent<EnemyAnimator>();
            if (!heavy && animator != null && animator.UsesFlight(ByBlast)) { turn = 0f; yawSpin = 0f; faceBlast = true; } // le clip d'envol bascule déjà le corps
            Phase = heavy ? ThrowPhase.Slide : ThrowPhase.Air;
        }

        public const int MaxBlasted = 6;
        static readonly System.Collections.Generic.List<EnemyThrow> blasted = new System.Collections.Generic.List<EnemyThrow>();
        static Bounds playArea;
        static int playScene = -1;

        /// Tué par une explosion : projeté à l'opposé du centre. Un lourd, un corps déjà à terre ou un de trop en l'air reste sur place.
        public static bool Blast(EnemyHealth enemy, Vector3 centre, float radius, Vector3 fallback = default)
        {
            var animator = enemy.GetComponent<EnemyAnimator>();
            if (animator == null || !animator.UsesFlight(true)) return false;
            float weight = ImpactRules.Weight(enemy.Data != null ? enemy.Data.scale : 1f);
            if (!enemy.IsDead || ImpactRules.IsHeavy(weight)) return false;
            blasted.RemoveAll(b => b == null || b.Phase != ThrowPhase.Air && b.Phase != ThrowPhase.Slide);
            var self = enemy.GetComponent<EnemyThrow>();
            if (self != null && self.IsDown) return false;
            var gap = enemy.transform.position - centre; gap.y = 0f;
            if (blasted.Count >= MaxBlasted || gap.magnitude > radius * animator.BlastNear) { animator.BlownFrom(centre); return false; }
            int scene = enemy.gameObject.scene.handle.GetHashCode();
            if (scene != playScene || playArea.size == Vector3.zero)
            {
                var vehicle = FindAnyObjectByType<Vehicle>();
                playArea = vehicle != null ? vehicle.area : VehicleBuilder.PlayArea(enemy.transform.position);
                playScene = scene;
            }
            if (fallback == default) fallback = -enemy.transform.forward;
            self = On(enemy);
            self.Begin(true, ImpactRules.BlastLaunch(centre, enemy.transform.position, radius, fallback), 0f, weight, null, playArea);
            blasted.Add(self);
            return true;
        }
        bool faceBlast;

        /// Tué par autre chose pendant qu'il est au sol : il y reste.
        public void OnDeath()
        {
            if (Phase == ThrowPhase.Shove) Phase = ThrowPhase.None;
            else if (Phase == ThrowPhase.Rising || Phase == ThrowPhase.Lying) { Phase = ThrowPhase.Lying; phaseUntil = Time.time + SettleSeconds; }
        }

        /// La voiture l'écarte (vivant). Rend le déplacement réellement obtenu.
        public Vector3 Shift(Vector3 delta)
        {
            var from = transform.position;
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                from = agent.nextPosition;
                agent.Move(delta);
                return agent.nextPosition - from;
            }
            if (IsDown) Sweep(delta, false);
            return transform.position - from;
        }

        /// Cadence du clip de chute : le corps est déjà couché quand il touche le sol, jamais posé sur ses pieds.
        public float FallRate(float clipLength) => Mathf.Clamp(clipLength / Mathf.Max(0.35f, airTotal), 1f, 7f);

        /// Cadence du clip d'envol : le dos touche le sol en même temps que la trajectoire.
        public float FlightRate(float landing) => Mathf.Clamp(landing / Mathf.Max(0.1f, airTotal), 0.6f, 3f);

        void Update()
        {
            float dt = Time.deltaTime;
            if (Phase == ThrowPhase.None || dt <= 0f) return;
            switch (Phase)
            {
                case ThrowPhase.Shove:
                    velocity = Vector3.MoveTowards(velocity, Vector3.zero, ImpactRules.SlideFriction * dt);
                    if (agent != null && agent.enabled && agent.isOnNavMesh) agent.Move(velocity * dt);
                    if (velocity == Vector3.zero) Phase = ThrowPhase.None;
                    break;
                case ThrowPhase.Air: Fly(dt); break;
                case ThrowPhase.Slide: Slide(dt); break;
                case ThrowPhase.Lying:
                    if (health.IsDead || Time.time < phaseUntil) KeepOutOfWalls();
                    if (Time.time < phaseUntil) break;
                    if (health.IsDead) Phase = ThrowPhase.None; // repos définitif
                    else Rise();
                    break;
                case ThrowPhase.Rising:
                    if (Time.time < phaseUntil) break;
                    Phase = ThrowPhase.None;
                    if (agent != null && agent.isOnNavMesh) agent.isStopped = false;
                    break;
            }
        }

        void LateUpdate()
        {
            if (visual == null || !IsDown) return;
            // Pirouette autour du bassin, toujours finie à plat une fois au sol.
            if (Phase != ThrowPhase.Air) angle = Mathf.MoveTowards(angle, angle < -180f ? -360f : 0f, 900f * Time.deltaTime);
            var rotation = Quaternion.AngleAxis(angle, spinAxis);
            var centre = Vector3.up * (0.9f * scale);
            visual.localRotation = rotation;
            visual.localPosition = visualRest + centre - rotation * centre;
        }

        // ------------------------------------------------------------------ trajectoire

        void Fly(float dt)
        {
            airTime += dt;
            float k = Mathf.Clamp01(airTime / airTotal);
            angle = turn <= -360f ? turn * k : turn * Mathf.Sin(k * Mathf.PI);
            transform.Rotate(0f, yawSpin * dt, 0f);
            var away = new Vector3(-velocity.x, 0f, -velocity.z);
            if (faceBlast && away.sqrMagnitude > 0.5f) // il part à la renverse, face à l'explosion
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(away), 900f * dt);

            velocity.y -= ImpactRules.Gravity * dt;
            Sweep(new Vector3(velocity.x, 0f, velocity.z) * dt, true);
            var at = transform.position;
            float drop = velocity.y * dt;
            if (drop > 0f && Hit(at + Vector3.up, Vector3.up, 0.9f * scale + drop, out _)) { velocity.y = 0f; drop = 0f; } // plafond
            bool ground = Ground(at, 0.6f + Mathf.Max(0f, -drop), out float y);
            at.y += drop;
            if (velocity.y <= 0f && ground && at.y <= y)
            {
                at.y = y;
                velocity.x *= 0.7f; velocity.z *= 0.7f;
                if (!bounced && velocity.y < -3f) { bounced = true; velocity.y *= -0.25f; }
                else { velocity.y = 0f; Phase = ThrowPhase.Slide; }
            }
            transform.position = at;
            KeepOutOfWalls();
            if (airTime > MaxAir || at.y < safe.y - 12f) { transform.position = safe; velocity = Vector3.zero; Phase = ThrowPhase.Slide; } // jamais perdu hors de la carte
        }

        void Slide(float dt)
        {
            velocity.y = 0f;
            velocity = Vector3.MoveTowards(velocity, Vector3.zero, ImpactRules.SlideFriction * dt);
            Sweep(velocity * dt, true);
            KeepOutOfWalls();
            var at = transform.position;
            if (Ground(at, 1f, out float y)) { at.y = y; transform.position = at; }
            else { airTime = Mathf.Min(airTime, 1f); Phase = ThrowPhase.Air; turn = 0f; return; } // glissé par-dessus un bord
            if (velocity != Vector3.zero) return;
            Phase = ThrowPhase.Lying;
            phaseUntil = Time.time + (health.IsDead ? SettleSeconds : downSeconds);
            if (!health.IsDead) LayCapsule();
        }

        /// Avance jusqu'au décor au plus ; glisse le long, sans rebond exagéré.
        void Sweep(Vector3 delta, bool own)
        {
            var allowed = VehicleRules.KeepInside(transform.position, delta, area);
            if (own && allowed != delta) velocity = VehicleRules.KeepInside(transform.position, velocity, area);
            delta = allowed;
            for (int pass = 0; pass < 2; pass++)
            {
                float length = delta.magnitude;
                if (length < 0.0001f) return;
                var way = delta / length;
                if (!CapsuleHit(way, length + 0.05f, out var hit)) { transform.position += delta; return; }
                float free = Mathf.Clamp(hit.distance - 0.05f, 0f, length);
                transform.position += way * free;
                var normal = new Vector3(hit.normal.x, 0f, hit.normal.z).normalized;
                if (own)
                {
                    float into = Vector3.Dot(velocity, normal);
                    if (into < 0f) velocity -= normal * (into * 1.15f);
                }
                delta = Vector3.ProjectOnPlane(way * (length - free), normal);
            }
        }

        /// Couché, le corps dépasse d'1,80 m : sans cela la tête traverserait le mur contre lequel il s'arrête.
        void KeepOutOfWalls()
        {
            if (head == null) return;
            var from = transform.position + Vector3.up * 0.3f;
            var to = head.position; to.y = Mathf.Max(to.y, from.y);
            var way = to - from;
            float length = way.magnitude + 0.15f * scale;
            if (length < 0.4f || !Hit(from, way.normalized, length, out var hit) || hit.normal.y > 0.6f) return;
            var back = -new Vector3(way.x, 0f, way.z).normalized * (length - hit.distance);
            Sweep(Vector3.ClampMagnitude(back, 6f * Time.deltaTime), false);
        }

        // ------------------------------------------------------------------ au sol, puis debout

        /// Une balle doit toucher le corps couché, pas le vide au-dessus.
        void LayCapsule()
        {
            if (capsule == null || head == null) return;
            var local = transform.InverseTransformPoint(head.position);
            bool alongX = Mathf.Abs(local.x) > Mathf.Abs(local.z);
            capsule.direction = alongX ? 0 : 2;
            capsule.center = new Vector3(local.x * 0.5f, capsule.radius, local.z * 0.5f);
        }

        void Rise()
        {
            if (capsule != null) { capsule.direction = 1; capsule.center = capsuleCenter; }
            var stand = Reachable(transform.position);
            transform.position = stand;
            if (agent != null)
            {
                agent.enabled = true;
                agent.Warp(stand);
                if (!agent.isOnNavMesh) agent.Warp(safe);
                if (agent.isOnNavMesh) agent.isStopped = true;
            }
            if (visual != null) { visual.localRotation = Quaternion.identity; visual.localPosition = visualRest; }
            Phase = ThrowPhase.Rising;
            phaseUntil = Time.time + RiseSeconds;
        }

        /// Endroit d'où il peut rejoindre son point de départ, en revenant vers lui s'il le faut.
        Vector3 Reachable(Vector3 from)
        {
            var path = new NavMeshPath();
            for (float k = 0f; k < 1f; k += 0.1f)
                if (NavMesh.SamplePosition(Vector3.Lerp(from, safe, k), out var spot, 1.2f, NavMesh.AllAreas)
                    && NavMesh.CalculatePath(spot.position, safe, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete)
                    return spot.position;
            return safe;
        }

        // ------------------------------------------------------------------ décor

        static readonly RaycastHit[] hits = new RaycastHit[32];

        bool IsScenery(Collider c) => !(c is CharacterController) && (striker == null || !c.transform.IsChildOf(striker))
            && c.GetComponentInParent<EnemyHealth>() == null;

        bool Ground(Vector3 at, float reach, out float y)
        {
            bool found = Hit(at + Vector3.up * 0.6f, Vector3.down, reach + 0.05f, out var hit);
            y = hit.point.y;
            return found;
        }

        bool Hit(Vector3 from, Vector3 way, float distance, out RaycastHit best) =>
            Nearest(Physics.RaycastNonAlloc(from, way, hits, distance, ~0, QueryTriggerInteraction.Ignore), false, out best);

        bool CapsuleHit(Vector3 way, float distance, out RaycastHit best)
        {
            var low = transform.position + Vector3.up * 0.45f;
            var high = transform.position + Vector3.up * Mathf.Max(0.5f, 1.1f * scale);
            if (Nearest(Physics.CapsuleCastNonAlloc(low, high, Radius, way, hits, distance, ~0, QueryTriggerInteraction.Ignore), true, out best)) return true;
            // Déjà au contact d'un mur, la capsule ne le voit plus : un rayon tranche.
            if (!Hit(low, way, distance + Radius, out best)) return false;
            best.distance = Mathf.Max(0f, best.distance - Radius);
            return true;
        }

        bool Nearest(int count, bool skipOverlaps, out RaycastHit best)
        {
            best = default;
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                if (hits[i].distance >= nearest || skipOverlaps && hits[i].distance <= 0f || !IsScenery(hits[i].collider)) continue;
                nearest = hits[i].distance;
                best = hits[i];
            }
            return nearest < float.PositiveInfinity;
        }
    }
}
