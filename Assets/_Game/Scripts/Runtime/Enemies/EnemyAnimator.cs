using Game.Data;
using UnityEngine;

namespace Game.Runtime
{
    /// Traduit l'état FSM en clip joué (parité web setEnemyLoco : fondu 0.2 s,
    /// mort 0.18 s puis pose figée à la fin du clip — « frozen pose » du web).
    /// Les mouvements en plus (EnemyMotions) sont purement visuels : dégâts, vitesses et portées n'en dépendent pas.
    public class EnemyAnimator : MonoBehaviour
    {
        EnemyController controller;
        AnimationDriver driver;
        EnemyHealth health;
        AnimRole current = AnimRole.Idle;
        bool started;
        bool frozen;
        float smoothedSpeed;
        WeaponHolder holder;
        ThrowPhase seenPhase;
        int seenThrow;

        AnimationLibrary library;
        EnemyMotions motions = new EnemyMotions();
        Transform hips, spine;
        MotionClip walk, run, aim;
        float scale = 1f;
        string special;              // clé du clip posé dans le rôle Special
        AnimRole strike = AnimRole.Attack;
        int strikes;
        float strikeUntil, nextFlinch, nextParry, nextHeal;
        bool strikeOwn, gestureFrees, risen, entered;

        const float LocoFade = 0.2f;  // web: setEnemyLoco crossFadeTo 0.2
        const float DeathFade = 0.18f; // web: killEnemy crossFadeTo 0.18
        const float PunchFollow = 0.8f; // après l'impact, le geste finit à cette vitesse
        const float KneelHeight = 0.63f, FlinchEvery = 0.7f, HealEvery = 4f;

        /// Clé du dernier mouvement particulier lancé (contrôles et tests).
        public string LastMotion { get; private set; }

        public void Init(EnemyController controller, AnimationDriver driver, WeaponHolder holder = null, AnimationLibrary library = null, EnemyData data = null)
        {
            this.holder = holder;
            this.controller = controller;
            this.driver = driver;
            this.library = library;
            if (library == null || library.motions == null || data == null) return;

            motions = EnemyMotions.For(data.id);
            scale = data.scale > 0f ? data.scale : 1f;
            foreach (var t in driver.GetComponentsInChildren<Transform>(true))
                if (t.name == "Hips") hips = t; else if (t.name == "Spine02") spine = t;
            walk = Assign(AnimRole.Walk, motions.walk);
            run = Assign(AnimRole.Run, motions.run);
            Assign(AnimRole.Idle, motions.guard);
            aim = library.Motion(motions.aim);

            health = GetComponent<EnemyHealth>();
            if (health != null) { health.Damaged += Flinch; health.Blocked += OnBlocked; }
            actions = GetComponent<EnemyActions>();
            controller.Struck += OnStruck;
            controller.PunchLanded += _ => { if (strikeOwn) driver.SetRate(PunchFollow); };
            if (actions != null) actions.Threw += () => OnActed(SpecialAct.Throw);
            if (holder != null) holder.OneHanded = motions.oneHanded;
            var specials = GetComponent<EnemySpecials>();
            if (specials != null) specials.Acted += OnActed;
        }

        MotionClip Assign(AnimRole role, string key)
        {
            var motion = library.Motion(key);
            if (motion != null) driver.SetClip(role, motion.clip);
            return motion;
        }

        // ------------------------------------------------------------------ gestes du haut du corps

        bool Gesture(string key, float seconds = 0f, float peak = 1f, bool frees = true, bool carryLeft = false)
        {
            var motion = library != null ? library.Motion(key) : null;
            if (motion == null || !driver.PlayGesture(motion.clip, seconds, peak)) return false;
            gestureFrees = frees;
            if (holder != null) holder.CarryLeft = carryLeft;
            LastMotion = key;
            return true;
        }

        bool Busy => controller.State == EnemyState.Dead || controller.IsDown || controller.IsSuppressed;

        void Flinch(EnemyHealth hit)
        {
            if (hit.IsDead || motions.heavy && !hit.LastHitBlast || Busy || driver.IsGesturing || Time.time < nextFlinch || Time.time < strikeUntil) return;
            nextFlinch = Time.time + FlinchEvery;
            string key = hit.LastHitHead ? EnemyMotions.HitHead : EnemyMotions.Pick(EnemyMotions.BodyHits, Random.value, k => library.Motion(k) != null);
            Gesture(key, 0f, 0.85f, frees: false); // il garde son arme en main
        }

        /// Lourd bousculé par un véhicule : il encaisse debout, mais ça se voit.
        void ShowShove()
        {
            var thrown = controller.Thrown;
            if (library == null || thrown == null || thrown.Phase != ThrowPhase.Shove || thrown.Count == seenShove) return;
            seenShove = thrown.Count;
            if (controller.State != EnemyState.Dead) Gesture(EnemyMotions.Pick(EnemyMotions.BodyHits, Random.value, k => library.Motion(k) != null), 0f, 1f, frees: false);
        }
        int seenShove;

        void OnBlocked()
        {
            if (Busy || Time.time < nextParry) return;
            nextParry = Time.time + 0.45f;
            Gesture(EnemyMotions.Parry, 0f, 1f, frees: false);
        }

        void OnActed(SpecialAct act)
        {
            if (Busy) return;
            if (act == SpecialAct.Throw) Gesture(EnemyMotions.Throw, 0f, 1f, carryLeft: true);
            else if (act == SpecialAct.Order && !driver.IsGesturing) Gesture(EnemyMotions.Order, 0f, 1f, carryLeft: true);
            else if (act == SpecialAct.Heal && !driver.IsGesturing && Time.time >= nextHeal)
            {
                nextHeal = Time.time + HealEvery;
                Gesture(EnemyMotions.Heal, 0f, 1f, carryLeft: true);
            }
        }

        // ------------------------------------------------------------------ coups de mêlée

        /// Un coup vient de porter. Deux rôles alternent pour enchaîner les coups en fondu.
        void OnStruck(float cooldown)
        {
            float contact = 0f, windup = controller.StrikeWindup;
            if (windup <= 0f && Time.time < strikeUntil - 0.05f) return; // geste long : il couvre plusieurs coups
            MotionClip motion = null;
            for (int i = 0; i < motions.attacks.Length && motion == null; i++)
                motion = library.Motion(motions.attacks[(strikes + i) % motions.attacks.Length]);
            if (motion == null) return;
            strikes++;
            var next = strike == AnimRole.Attack ? AnimRole.Special : AnimRole.Attack;
            driver.SetClip(next, motion.clip);
            driver.Replay(next, 0.1f);
            float seconds = EnemyMotions.StrikeSeconds(motion.clip.length, cooldown);
            if (windup > 0f && (contact = EnemyMotions.Contact(motion.key)) > 0f) seconds = motion.clip.length * windup / contact / Mathf.Max(0.05f, controller.TimeScale); // le poing arrive avec les dégâts
            driver.SetRate(motion.clip.length / seconds);
            strike = current = next;
            strikeUntil = Time.time + seconds;
            strikeOwn = started = true;
            special = null;
            LastMotion = motion.key;
        }

        // ------------------------------------------------------------------ mort

        /// Projeté par une voiture ou une explosion : clip d'envol. Un lourd garde sa mort au sol ; sans clip, la chute commune.
        void PickFlight()
        {
            if (!NewThrows) return;
            var motion = library.Motion(motions.heavy ? EnemyMotions.Pick(motions.deaths, Random.value, k => library.Motion(k) != null) : EnemyMotions.Flight);
            flight = motion != null && !motions.heavy;
            if (motion == null) return;
            driver.SetClip(AnimRole.Dead, motion.clip);
            LastMotion = motion.key;
        }
        bool flight;

        /// Réglages de MotionLibrary, un par cause.
        public bool UsesFlight(bool blast) => library != null && library.motions != null && (blast ? library.motions.blastThrows : library.motions.carThrows);
        bool NewThrows => controller.Thrown != null && UsesFlight(controller.Thrown.ByBlast);

        /// Part du rayon où l'explosion fait décoller.
        public float BlastNear => library.motions.blastNear;

        /// Soufflé sans décoller : il part à la renverse, face au centre.
        public void BlownFrom(Vector3 centre)
        {
            var to = centre - transform.position; to.y = 0f;
            if (to.sqrMagnitude > 0.01f) blownFacing = Quaternion.LookRotation(to);
        }
        Quaternion? blownFacing;
        bool turning;

        /// Mort tirée au sort, parmi celles qui ne traversent pas un mur.
        void PickDeath()
        {
            if (library == null || library.motions == null) return;
            if (controller.IsSuppressed && controller.SuppressedBy == SuppressCause.Shock && !health.LastHitBlast && HasRoom(EnemyMotions.ShockDeath))
            {
                driver.SetClip(AnimRole.Dead, library.Motion(EnemyMotions.ShockDeath).clip);
                LastMotion = EnemyMotions.ShockDeath;
                return;
            }
            bool blast = health != null && health.LastHitBlast;
            if (blast && !motions.heavy && blownFacing.HasValue && HasRoom(EnemyMotions.BlastDeaths[0], blownFacing.Value))
            {
                turning = true;
                driver.SetClip(AnimRole.Dead, library.Motion(EnemyMotions.BlastDeaths[0]).clip);
                LastMotion = EnemyMotions.BlastDeaths[0];
                return;
            }
            string key = EnemyMotions.Pick(blast && !motions.heavy ? EnemyMotions.BlastDeaths : motions.deaths, Random.value, HasRoom);
            if (key == null && blast) key = EnemyMotions.Pick(motions.deaths, Random.value, HasRoom);
            if (key == null) return;
            driver.SetClip(AnimRole.Dead, library.Motion(key).clip);
            LastMotion = key;
        }

        bool HasRoom(string key) => HasRoom(key, transform.rotation);

        bool HasRoom(string key, Quaternion facing)
        {
            var motion = library.Motion(key);
            if (motion == null) return false;
            var way = facing * new Vector3(motion.reach.x, 0f, motion.reach.y) * scale;
            if (way.sqrMagnitude < 0.01f) return true;
            foreach (var hit in Physics.RaycastAll(transform.position + Vector3.up * 0.5f, way.normalized, way.magnitude, ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider.GetComponentInParent<EnemyHealth>() == null && !(hit.collider is CharacterController)) return false;
            return true;
        }

        // ------------------------------------------------------------------ mouvement entier

        /// Mouvement posé dans le rôle Special, ou null pour suivre la règle commune.
        MotionClip SpecialMotion(bool down)
        {
            if (library == null || library.motions == null || controller.State == EnemyState.Dead) return null;
            if (down)
            {
                if (!NewThrows || controller.Thrown.Phase != ThrowPhase.Rising) { risen = false; return null; }
                if (!risen) // couché sur le dos ou sur le ventre : pas le même relevé
                {
                    risen = true;
                    bool back = spine == null || Vector3.Dot(spine.forward, Vector3.up) > 0f;
                    riseKey = back ? EnemyMotions.RiseBack : EnemyMotions.RiseFront;
                }
                return library.Motion(riseKey);
            }
            if (controller.IsSuppressed)
                return controller.SuppressedBy == SuppressCause.Shock ? library.Motion(EnemyMotions.Shock)
                    : controller.SuppressedBy == SuppressCause.Flash ? library.Motion(EnemyMotions.Dazed) : null;
            if (actions != null && actions.Current != null) return library.Motion(actions.Current);
            return controller.State == EnemyState.Attack && !controller.IsMelee ? aim : null;
        }
        string riseKey;
        EnemyActions actions;

        void Update()
        {
            if (controller == null || driver == null || frozen) return;

            float speed = controller.MoveSpeed;
            smoothedSpeed = Mathf.Lerp(smoothedSpeed, speed, 1f - Mathf.Exp(-10f * Time.deltaTime)); // pas de clignotement marche/arrêt
            if (actions == null) actions = GetComponent<EnemyActions>();
            bool down = controller.IsDown;
            bool dead = controller.State == EnemyState.Dead;
            ShowShove();
            if (down && controller.Thrown.Count != seenThrow) PickFlight();
            var role = down ? AnimRole.Dead : EnemyLocoMap.RoleFor(controller.State, smoothedSpeed, controller.RunSpeed, controller.IsMelee, controller.IsSuppressed);

            if (role != AnimRole.Attack || !strikeOwn) strikeOwn = strikeOwn && role == AnimRole.Attack;
            if (strikeOwn) role = strike; // le dernier coup tient jusqu'au suivant
            var motion = SpecialMotion(down);
            if (motion != null) role = AnimRole.Special;
            if (dead && current != AnimRole.Dead && !down) PickDeath();
            if (dead || down) driver.StopGesture();
            if (turning) transform.rotation = Quaternion.RotateTowards(transform.rotation, blownFacing.Value, 1100f * Time.deltaTime);

            if (!entered && started && !dead && !down) { entered = true; if (motions.entrance != null) Gesture(motions.entrance); }

            bool kneeling = motion != null && motion == aim;
            if (actions == null || actions.Current == null) controller.SetPosture(kneeling && driver.TimeIn(AnimRole.Special) > 0.3f ? KneelHeight : 1f);

            if (holder != null)
            {
                holder.Aiming = controller.State == EnemyState.Attack && !controller.IsMelee && !controller.IsSuppressed && !down;
                holder.Stowed = dead && controller.Looted;
                holder.FreeArms = dead || down || controller.State == EnemyState.Attack && controller.IsMelee && !controller.IsSuppressed
                    || motion != null && !kneeling || driver.IsGesturing && gestureFrees;
                if (dead || down || role == strike && strikeOwn) holder.CarryLeft = false;
            }

            if (motion != null && (!started || current != AnimRole.Special || special != motion.key))
            {
                driver.SetClip(AnimRole.Special, motion.clip);
                driver.Replay(AnimRole.Special, LocoFade, loop: motion.loop);
                driver.SetRate(down ? motion.clip.length / EnemyThrow.RiseSeconds
                    : actions != null && actions.Current == motion.key ? motion.clip.length / Mathf.Max(0.1f, actions.Seconds) : 1f);
                special = LastMotion = motion.key;
                current = role;
                started = true;
            }
            else if (motion == null && (!started || role != current))
            {
                driver.Play(role, role == AnimRole.Dead ? DeathFade : LocoFade, loop: role != AnimRole.Dead);
                current = role;
                special = null;
                started = true;
            }

            if (down && (controller.Thrown.Phase != seenPhase || controller.Thrown.Count != seenThrow))
            {
                seenPhase = controller.Thrown.Phase; seenThrow = controller.Thrown.Count;
                float fall = driver.ClipLength(AnimRole.Dead);
                if (seenPhase == ThrowPhase.Rising && motion != null) { }
                else if (seenPhase == ThrowPhase.Rising) driver.Rewind(AnimRole.Dead, fall / EnemyThrow.RiseSeconds);
                else if (flight) driver.SetRate(controller.Thrown.FlightRate(EnemyMotions.FlightLanding));
                else if (NewThrows && motions.heavy) driver.SetRate(1.4f);
                else driver.SetRate(controller.Thrown.FallRate(fall));
            }

            // Cadence des pas calée sur la vitesse réelle ; ralentie avec le slow-mo pour les clips sur place.
            if (current == AnimRole.Walk) driver.SetRate(EnemyLocoMap.LegRate(smoothedSpeed, Stride(walk, controller.WalkSpeed)));
            else if (current == AnimRole.Run) driver.SetRate(EnemyLocoMap.LegRate(smoothedSpeed, Stride(run, controller.RunSpeed)));
            else if (current != AnimRole.Dead && motion == null && !strikeOwn) driver.SetRate(controller.TimeScale);

            if (current == AnimRole.Dead && dead)
            {
                float length = driver.ClipLength(AnimRole.Dead);
                if (length <= 0f || driver.IsOver(AnimRole.Dead))
                {
                    driver.FreezePose();
                    frozen = true;
                }
            }
        }

        /// Vitesse à laquelle les pieds du clip ne glissent pas, pour ce gabarit.
        float Stride(MotionClip motion, float common) => motion != null && motion.speed > 0f ? motion.speed * scale : common;
    }
}
