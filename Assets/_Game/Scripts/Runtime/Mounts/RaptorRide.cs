using System;
using System.Collections.Generic;
using Game.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Runtime
{
    /// Raptor monture, obtenu par la Série de points : il atterrit sous le joueur, le porte une durée limitée, puis repart.
    /// On tire depuis la selle avec son arme et on mord ; le joueur reste touchable et perd ses PV normalement.
    /// Le raptor a son propre CharacterController, au moins aussi large que le joueur : là où il passe, on peut descendre.
    public class RaptorRide : MonoBehaviour
    {
        public const float Duration = 30f, Speed = 7.5f, Acceleration = 14f, TurnRate = 200f, JumpSpeed = 7.5f, Gravity = 18f;
        public const float BiteReach = 3f, BiteCooldown = 1f;
        const float BodyRadius = 0.5f, BodyHeight = 2.1f, BiteHitDelay = 0.24f, ArriveSeconds = 0.55f, BiteCone = 0.35f;
        const int IgnoreRaycastLayer = 2; // les tirs et la vue des ennemis traversent le raptor et atteignent le cavalier

        PlayerMotor motor;
        PlayerHealth health;
        WeaponController weapon;
        PlayerViewController view;
        PlayerAvatar avatar;
        PlayerMount mount;
        WaveManager waves;
        PlaceholderLibrary props;
        AudioKit audioKit;

        InputActionMap map;
        InputAction move, jump, fire, aim, reload, bite, leave;

        GameObject raptor;
        CharacterController body;
        AnimationDriver driver;
        RiderPose rider;
        LayerMask footMask;
        Vector3 velocity;
        float vertical, endsAt, controlAt, nextBite, onceUntil, biteHitAt = -1f, lastShot = -10f;
        int boardedFrame;

        public bool IsRiding => raptor != null;
        public float TimeLeft => IsRiding ? Mathf.Max(0f, endsAt - Time.time) : 0f;
        public Transform Raptor => raptor != null ? raptor.transform : null;
        public float CurrentSpeed => new Vector2(velocity.x, velocity.z).magnitude;
        /// Vrai pendant la transformation, qui interdit la monture.
        public Func<bool> Blocked;

        public static RaptorRide Install(PlayerMotor motor, PlayerLook look, PlayerHealth health, WeaponController weapon, PlayerViewController view,
            PlayerDance dance, PlayerAvatar avatar, WaveManager waves, PlaceholderLibrary props, AudioKit audioKit)
        {
            var ride = motor.gameObject.AddComponent<RaptorRide>();
            ride.motor = motor; ride.health = health; ride.weapon = weapon; ride.view = view; ride.avatar = avatar;
            ride.waves = waves; ride.props = props; ride.audioKit = audioKit;
            ride.mount = PlayerMount.For(motor, look, health, weapon, view, dance, avatar);
            health.Died += ride.End; // avant PlayerViewController (abonné dans son Start) : il retrouve un joueur à pied
            weapon.Fired += () => ride.lastShot = Time.time;
            return ride;
        }

        void Awake()
        {
            map = new InputActionMap("Raptor");
            move = map.AddAction("Move");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddBinding("<Gamepad>/leftStick");
            jump = Button("Jump", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            fire = Button("Fire", "<Keyboard>/e", "<Gamepad>/rightTrigger", "<Mouse>/leftButton");
            aim = Button("Aim", "<Keyboard>/q", "<Gamepad>/leftTrigger", "<Mouse>/rightButton");
            reload = Button("Reload", "<Keyboard>/f", "<Gamepad>/buttonWest");
            bite = Button("Bite", "<Keyboard>/x", "<Gamepad>/rightShoulder");
            leave = Button("Leave", "<Keyboard>/5", "<Keyboard>/tab", "<Gamepad>/leftShoulder");
        }

        InputAction Button(string name, params string[] paths)
        {
            var action = map.AddAction(name, InputActionType.Button);
            foreach (var path in paths) action.AddBinding(path);
            return action;
        }

        void OnDisable() => map.Disable();
        void OnDestroy() { if (raptor != null) Destroy(raptor); }

        static readonly Collider[] overlaps = new Collider[16];

        /// Appelle le raptor sous le joueur. Faux (rien n'est dépensé) s'il n'y a pas la place ou si le joueur est déjà monté ou transformé.
        public bool TrySummon()
        {
            if (IsRiding || mount.IsMounted || health.Health <= 0f || (Blocked != null && Blocked())) return false;
            if (!HasRoom()) { CalloutEvents.Raise("PAS DE PLACE POUR LE RAPTOR"); return false; }

            var go = new GameObject("RaptorMount") { layer = IgnoreRaycastLayer };
            go.transform.SetPositionAndRotation(transform.position, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            if (!mount.Board(go.transform, showBody: true)) { Destroy(go); return false; }
            raptor = go;
            body = go.AddComponent<CharacterController>();
            body.radius = BodyRadius; body.height = BodyHeight; body.center = Vector3.up * (BodyHeight * 0.5f + 0.02f);
            body.minMoveDistance = 0f; body.stepOffset = 0.45f; body.slopeLimit = 50f;
            Transform seat = null;
            if (props != null && props.raptorModel != null)
            {
                var visual = Instantiate(props.raptorModel, go.transform);
                foreach (var c in visual.GetComponentsInChildren<Collider>()) c.enabled = false;
                foreach (var t in visual.GetComponentsInChildren<Transform>(true)) if (t.name == "Seat") seat = t;
                if (props.raptorAnimations != null)
                {
                    var animator = visual.GetComponent<Animator>();
                    if (animator == null) animator = visual.AddComponent<Animator>();
                    driver = visual.AddComponent<AnimationDriver>();
                    driver.Bind(animator, props.raptorAnimations);
                    Once(props.raptorArrive, 0f);
                }
            }
            weapon.enabled = true; // l'arme reste en main ; seul le raptor sort de sa ligne de tir
            footMask = weapon.hitMask;
            weapon.hitMask = footMask & ~(1 << IgnoreRaycastLayer);
            rider = RiderPose.Attach(avatar, seat, go.transform, () => mount.OrbitYaw);
            velocity = Vector3.zero; vertical = -2f; biteHitAt = -1f;
            endsAt = Time.time + Duration;
            controlAt = Time.time + ArriveSeconds;
            nextBite = controlAt;
            boardedFrame = Time.frameCount;
            map.Enable();
            if (audioKit != null) audioKit.Play("melee");
            CalloutEvents.Raise("RAPTOR !");
            mount.FollowSeat(go.transform.position, go.transform.eulerAngles.y);
            return true;
        }

        bool HasRoom()
        {
            var low = transform.position + Vector3.up * (BodyRadius + 0.12f);
            var high = transform.position + Vector3.up * (BodyHeight - BodyRadius);
            int count = Physics.OverlapCapsuleNonAlloc(low, high, BodyRadius, overlaps, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (!overlaps[i].transform.IsChildOf(transform) && overlaps[i].GetComponentInParent<EnemyHealth>() == null) return false;
            return true;
        }

        void Update()
        {
            if (!IsRiding) return;
            if (Time.timeScale == 0f) { weapon.FireHeld = weapon.AimHeld = false; return; } // pause
            if (Time.time >= endsAt) { End(); return; }
            if (leave.WasPressedThisFrame() && Time.frameCount > boardedFrame) { End(); return; }

            bool ready = Time.time >= controlAt;
            var stick = ready ? Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f) : Vector2.zero;
            var root = raptor.transform;
            var wanted = Quaternion.Euler(0f, root.eulerAngles.y + mount.OrbitYaw, 0f) * new Vector3(stick.x, 0f, stick.y);
            float speed = CurrentSpeed;
            if (wanted.sqrMagnitude > 0.01f)
            {
                // Le regard ne tourne pas avec le raptor : l'orbite compense sa rotation.
                float before = root.eulerAngles.y;
                root.rotation = Quaternion.RotateTowards(root.rotation, Quaternion.LookRotation(wanted), TurnRate * Time.deltaTime);
                mount.OrbitYaw = Mathf.DeltaAngle(0f, mount.OrbitYaw - Mathf.DeltaAngle(before, root.eulerAngles.y));
            }
            float facing = wanted.sqrMagnitude > 0.01f ? Mathf.Clamp01(Vector3.Dot(root.forward, wanted.normalized)) : 0f;
            speed = Mathf.MoveTowards(speed, Speed * wanted.magnitude * facing, Acceleration * Time.deltaTime);
            velocity = root.forward * speed;

            if (body.isGrounded)
            {
                vertical = -2f;
                if (ready && jump.WasPressedThisFrame())
                {
                    vertical = JumpSpeed;
                    Once(props.raptorJump, 0.08f);
                }
            }
            else vertical -= Gravity * Time.deltaTime;
            var from = root.position;
            body.Move((velocity + Vector3.up * vertical) * Time.deltaTime);
            var real = (root.position - from) / Mathf.Max(1e-4f, Time.deltaTime); real.y = 0f;
            if (speed > 1f && real.magnitude < speed * 0.5f) velocity = root.forward * real.magnitude; // arrêté par un mur

            weapon.FireHeld = fire.IsPressed();
            weapon.AimHeld = aim.IsPressed();
            if (reload.WasPressedThisFrame()) weapon.RequestReload();
            if (ready && bite.WasPressedThisFrame()) Bite();
            if (biteHitAt > 0f && Time.time >= biteHitAt) { biteHitAt = -1f; BiteHit(); }
            Animate();
        }

        /// Clip joué une fois (arrivée, saut, morsure) ; la marche reprend juste avant sa dernière image.
        void Once(AnimationClip clip, float fade)
        {
            if (driver == null || clip == null) return;
            driver.PlayOneShot(clip, fade, null);
            onceUntil = Time.time + clip.length - 0.08f;
        }

        void Animate()
        {
            if (driver == null || Time.time < onceUntil) return;
            float speed = CurrentSpeed;
            if (speed < 0.3f) { driver.Play(AnimRole.Idle, 0.25f); return; }
            bool run = speed > 4.2f;
            driver.Play(run ? AnimRole.Run : AnimRole.Walk, 0.18f);
            driver.SetRate(speed / (run ? props.raptorRunStride : props.raptorWalkStride));
        }

        void Bite()
        {
            if (Time.time < nextBite) return;
            nextBite = Time.time + BiteCooldown;
            biteHitAt = Time.time + BiteHitDelay;
            if (props != null && props.raptorAnimations != null) Once(props.raptorAnimations.attack, 0.06f);
            if (audioKit != null) audioKit.Play("melee");
        }

        /// Les ennemis les plus proches devant, chacun une part des PV d'un ennemi ordinaire de la vague (StreakPower).
        void BiteHit()
        {
            var power = StreakRules.Power;
            var bitten = new List<EnemyHealth>();
            while (bitten.Count < power.raptorTargets)
            {
                var next = MeleeArc.Nearest(waves, raptor.transform, BiteReach, BiteCone, bitten);
                if (next == null) break;
                bitten.Add(next);
            }
            foreach (var enemy in bitten)
            {
                enemy.ApplyDamage(StreakRules.Damage(enemy, power.raptorShare));
                weapon.ReportVehicleHit(HitZone.Torso, enemy.IsDead, enemy);
            }
        }

        void LateUpdate()
        {
            if (!IsRiding) return;
            mount.ReadLook();
            var root = raptor.transform;
            mount.FollowSeat(root.position, root.eulerAngles.y);
            mount.ChaseCamera(root.position + Vector3.up * 2.35f, root.eulerAngles.y, 6f, weapon.AimHeld ? 3.4f : 5f);
            var holder = avatar.Holder;
            if (holder == null) return;
            holder.Aiming = weapon.AimHeld || Time.time - lastShot < 1.2f;
            var cam = mount.Camera.transform;
            if (holder.AimPoint == null) holder.AimPoint = () => cam.position + cam.forward * 40f;
        }

        /// Descend sur place (le raptor est au moins aussi large que le joueur : il y a toujours la place), tourné vers le regard.
        public void End()
        {
            if (!IsRiding) return;
            var gone = raptor;
            float yaw = gone.transform.eulerAngles.y + mount.OrbitYaw;
            map.Disable();
            raptor = null;
            body.enabled = false;
            if (rider != null) rider.Release();
            weapon.FireHeld = weapon.AimHeld = false;
            weapon.hitMask = footMask;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            mount.Alight(gone.transform.position);
            if (driver != null && props.raptorLeave != null)
            {
                driver.PlayOneShot(props.raptorLeave, 0.08f, null);
                Destroy(gone, props.raptorLeave.length);
            }
            else Destroy(gone);
            driver = null;
        }
    }

    /// Coups au corps à corps de la monture et de la transformation, à l'échelle des PV de la vague.
    public static class MeleeArc
    {
        public static EnemyHealth Nearest(WaveManager waves, Transform from, float reach, float cone, List<EnemyHealth> except = null)
        {
            EnemyHealth best = null;
            float bestDistance = reach;
            foreach (var e in waves.Alive)
                if (InArc(e, from, reach, cone, out float d) && d < bestDistance && (except == null || !except.Contains(e))) { best = e; bestDistance = d; }
            return best;
        }

        public static bool InArc(EnemyHealth enemy, Transform from, float reach, float cone, out float distance)
        {
            distance = float.MaxValue;
            if (enemy == null || enemy.IsDead) return false;
            var to = enemy.transform.position - from.position;
            if (Mathf.Abs(to.y) > 2.2f) return false;
            to.y = 0f;
            distance = to.magnitude;
            if (distance > reach || distance > 0.6f && Vector3.Dot(from.forward, to / distance) < cone) return false;
            var chest = from.position + Vector3.up * 1.2f; // pas à travers un mur
            return !PlayerMount.Cast(from, chest, (enemy.transform.position + Vector3.up * 1.2f - chest).normalized, distance, out _);
        }

        /// Part des PV d'un ennemi de base de la même vague : les gros ennemis ne perdent pas davantage.
        public static int ShareOfBaseHp(EnemyHealth enemy, float share)
        {
            float hpMult = enemy.Data != null ? Mathf.Max(1f, enemy.Data.hpMult) : 1f;
            return Mathf.Max(1, Mathf.CeilToInt(enemy.MaxHealth / hpMult * share - 0.001f)); // 15,000001 reste 15
        }
    }
}
