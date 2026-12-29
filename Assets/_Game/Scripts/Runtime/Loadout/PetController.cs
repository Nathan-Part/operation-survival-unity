using Game.Data;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Runtime
{
    /// Chien de guerre (web pet.js) : suit/poursuit/attaque via PetBrain, navigue au NavMesh,
    /// despawn après 30 s ou à 0 PV. Riposte des ennemis encaissée uniquement sur morsure réussie.
    public class PetController : MonoBehaviour
    {
        const float Despawn = 30f, LeaveSeconds = 1f, AtkCd = 1.4f, HitRange = 1.9f, Retaliate = 10f, SpeedFollow = 3.4f, SpeedChase = 4.6f; // web: pet.js
        public const float TargetHeight = 0.9f;
        const float AttackAnimSeconds = 22f / 24f, Fade = 0.12f; // web: PET_TARGET_H, ATTACK_DURATION

        const float MovingSpeed = 0.15f, IdleFade = 0.25f;

        public float Hp { get; internal set; }
        public float MaxHp { get; internal set; }
        public string DisplayName { get; private set; } = "Chien";
        public float TimeLeft => Mathf.Max(0f, diesAt - Time.time);

        // Posés par PetSession d'après le niveau du familier.
        public int Level { get; internal set; } = 1;
        public float BiteMult { get; internal set; } = 1f;
        /// Après chaque morsure réussie.
        public event System.Action<EnemyHealth> Bitten;
        /// Vrai pendant que le familier inflige des dégâts : l'élimination est à lui.
        public static bool Striking { get; private set; }
        /// Temps fini ou plus de vie : il se couche, puis disparaît.
        public bool Leaving { get; private set; }
        float leaveAt;

        /// Temps restant à partir de maintenant.
        public void Extend(float seconds) => diesAt = Time.time + seconds;

        public void Strike(EnemyHealth enemy, float share = 1f)
        {
            Striking = true;
            try { enemy.ApplyDamage(Mathf.Max(1, Mathf.RoundToInt(StreakRules.Damage(enemy, StreakRules.Power.petShare, StreakRules.Power.petMin) * BiteMult * share))); }
            finally { Striking = false; }
        }

        /// Dernier chien invoqué, pour que le HUD retrouve l'instance active sans câblage supplémentaire.
        public static PetController Current { get; private set; }

        Transform player;
        WaveManager waves;
        NavMeshAgent agent;
        PetState state = PetState.Idle;
        AnimationDriver driver;
        float strideSpeed = SpeedFollow;
        float diesAt, nextAtk, attackAnimEnd;

        public static PetController Summon(Vector3 pos, Transform player, WaveManager waves, PetVariant variant)
        {
            var pet = Summon(pos, player, waves, variant?.model, variant?.animations);
            if (variant == null) return pet;
            pet.DisplayName = variant.displayName;
            if (variant.strideSpeed > 0f) pet.strideSpeed = variant.strideSpeed;
            return pet;
        }

        public static PetController Summon(Vector3 pos, Transform player, WaveManager waves, GameObject model, AnimationLibrary animations = null)
        {
            var go = new GameObject("WarDog");
            go.transform.position = pos;
            var agent = go.AddComponent<NavMeshAgent>();
            agent.radius = 0.4f;
            agent.height = 0.9f;
            agent.speed = SpeedFollow;
            var p = go.AddComponent<PetController>();
            if (model != null)
            {
                var v = Instantiate(model, go.transform);
                FitToGround(v.transform, go.transform);
                if (animations != null)
                {
                    var animator = v.GetComponent<Animator>();
                    if (animator == null) animator = v.AddComponent<Animator>();
                    p.driver = v.AddComponent<AnimationDriver>();
                    p.driver.Bind(animator, animations);
                }
            }
            p.player = player;
            p.waves = waves;
            p.agent = agent;
            p.diesAt = Time.time + Despawn;
            p.Hp = p.MaxHp = StreakRules.Power.petHealth;
            Current = p;
            return p;
        }

        /// Hauteur normalisée sur le squelette et pattes au sol (web: groundAndScale).
        public static void FitToGround(Transform visual, Transform root, float height = TargetHeight)
        {
            if (!BoneRange(visual, root, out float low, out float high) || high - low < 1e-4f) return;
            visual.localScale *= height / (high - low);
            BoneRange(visual, root, out low, out _);
            visual.localPosition += Vector3.down * low;
        }

        static bool BoneRange(Transform visual, Transform root, out float low, out float high)
        {
            low = float.MaxValue; high = float.MinValue;
            foreach (var skin in visual.GetComponentsInChildren<SkinnedMeshRenderer>())
                foreach (var bone in skin.bones)
                {
                    if (bone == null) continue;
                    float y = root.InverseTransformPoint(bone.position).y;
                    low = Mathf.Min(low, y); high = Mathf.Max(high, y);
                }
            return high >= low;
        }

        /// Marche au rythme du déplacement réel (les pattes ne glissent pas), garde à l'arrêt, coup de patte à l'attaque.
        void Animate()
        {
            if (driver == null || Time.time < attackAnimEnd) return;
            float speed = agent.velocity.magnitude;
            if (speed < MovingSpeed && driver.HasClip(AnimRole.Idle)) { driver.Play(AnimRole.Idle, IdleFade); return; }
            driver.Play(AnimRole.Walk, Fade);
            driver.SetRate(speed < MovingSpeed ? 0f : speed / strideSpeed);
        }

        EnemyHealth Nearest(out float dist)
        {
            EnemyHealth best = null;
            dist = float.MaxValue;
            foreach (var e in waves.Alive)
            {
                if (e == null || e.IsDead) continue;
                float d = Vector3.Distance(transform.position, e.transform.position);
                if (d < dist) { dist = d; best = e; }
            }
            return best;
        }

        void Update()
        {
            if (Leaving) { Leave(); return; }
            if (Time.time >= diesAt || Hp <= 0f)
            {
                Leaving = true; leaveAt = Time.time;
                if (Current == this) Current = null;
                agent.enabled = false;
                if (driver != null && driver.HasClip(AnimRole.Dead)) driver.Play(AnimRole.Dead, Fade, loop: false);
                else if (driver != null) driver.SetRate(0f);
                return;
            }
            var target = Nearest(out float dt);
            bool has = target != null && dt <= PetBrain.DetectR;
            float dp = player != null ? Vector3.Distance(transform.position, player.position) : 0f;
            state = PetBrain.Decide(state, has, has ? dt : 99f, dp);
            switch (state)
            {
                case PetState.Follow:
                    agent.speed = SpeedFollow;
                    if (player) agent.SetDestination(player.position);
                    break;
                case PetState.Chase:
                    agent.speed = SpeedChase;
                    if (target) agent.SetDestination(target.transform.position);
                    break;
                case PetState.Attack:
                    agent.ResetPath();
                    if (target != null && Time.time >= nextAtk && dt <= HitRange)
                    {
                        Strike(target);
                        nextAtk = Time.time + AtkCd;
                        Vector3 toTarget = target.transform.position - transform.position; toTarget.y = 0f;
                        if (toTarget.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(toTarget);
                        if (driver != null) { driver.Play(AnimRole.Attack, Fade, loop: false); attackAnimEnd = Time.time + AttackAnimSeconds; }
                        if (!target.IsDead) Hp -= Retaliate; // riposte web
                        Bitten?.Invoke(target);
                    }
                    break;
                default:
                    agent.ResetPath();
                    break;
            }
            Animate();
        }

        /// Il se couche sur le côté, puis s'enfonce doucement.
        void Leave()
        {
            float t = (Time.time - leaveAt) / LeaveSeconds;
            if (t >= 1f) { Destroy(gameObject); return; }
            if (transform.childCount == 0) return;
            var body = transform.GetChild(0);
            if (driver == null || !driver.HasClip(AnimRole.Dead)) body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.Euler(0f, 0f, 80f), Time.deltaTime * 8f);
            if (t > 0.6f) transform.position += Vector3.down * (Time.deltaTime * 1.5f);
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
        }
    }
}
