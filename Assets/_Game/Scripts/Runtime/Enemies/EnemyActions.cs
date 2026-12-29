using Game.Data;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Runtime
{
    /// Actions qui occupent tout le corps : frappe au sol, roulade, rechargement couché. Une seule à la fois ; choc, mort ou EMP l'interrompt.
    /// Toutes les valeurs sont dans EnemyCombatConfig. Le clip est facultatif : sans lui, l'action garde ses règles.
    public class EnemyActions : MonoBehaviour
    {
        public const string Slam = "slam", Roll = "roll", Prone = "prone_reload";
        /// Instants des clips d'origine calés sur le jeu (s).
        public const float SlamImpact = 1.5f, SlamLength = 2.6f;

        EnemyData data;
        EnemyHealth health;
        EnemyController controller;
        NavMeshAgent agent;
        Transform player;
        PlayerHealth playerHealth;
        SlamSettings slam;
        RollSettings roll;
        ProneReloadSettings prone;
        RockSettings rock;
        float damageMult = 1f, scale = 1f;

        float started, until, readyAt, struckAt;
        int volleys;
        Vector3 way;
        bool hitDone;
        GameObject warning;

        /// Clé du mouvement en cours, null si aucun.
        public string Current { get; private set; }
        /// Durée totale de l'action en cours, pour caler le clip.
        public float Seconds => until - started;
        public float SlamRadius => slam != null ? slam.radius : 0f;

        public void Init(EnemyData data, EnemyCombatConfig config, EnemyController controller, Transform player, float damageMult)
        {
            this.data = data; this.controller = controller; this.player = player; this.damageMult = damageMult;
            health = GetComponent<EnemyHealth>();
            agent = GetComponent<NavMeshAgent>();
            playerHealth = player != null ? player.GetComponentInParent<PlayerHealth>() : null;
            scale = data.scale > 0f ? data.scale : 1f;
            slam = data.id == "boss" ? config.bossSlam : data.id == "juggernaut" ? config.juggernautSlam : null;
            roll = data.id == "rusher" || data.id == "ghost" ? config.dodgeRoll : null;
            prone = data.id == "sniper" ? config.sniperReload : null;
            rock = data.id == "tank" && config.tankRock.cooldown > 0f ? config.tankRock : null;
            if (slam != null) readyAt = Time.time + slam.firstDelay;
            if (roll != null) health.Damaged += OnDamaged;
            if (prone != null) controller.Volley += OnVolley;
        }

        float PlayerDistance()
        {
            var d = player.position - transform.position; d.y = 0f;
            return d.magnitude;
        }

        bool CanAct => player != null && Current == null && !health.IsDead && !controller.IsDown && !controller.IsSuppressed && Vehicle.Occupied == null;

        void Begin(string key, float seconds)
        {
            Current = key; started = Time.time; until = started + seconds; hitDone = false;
            controller.Hold(seconds);
        }

        void Finish()
        {
            if (Current == Prone) controller.SetProne(false);
            else if (Current == Roll) controller.SetPosture(1f);
            Current = null;
            controller.Hold(0f);
            if (warning != null) Destroy(warning);
        }

        // ------------------------------------------------------------------ roulade

        void OnDamaged(EnemyHealth hit)
        {
            if (hit.LastHitBlast || Time.time < readyAt || !CanAct || controller.State != EnemyState.Chase || PlayerDistance() < roll.minRange) return;
            readyAt = Time.time + roll.cooldown; // un essai par délai, réussi ou non
            if (Random.value < roll.chance) TryRoll(Random.value < 0.5f ? -1f : 1f);
        }

        /// Roule de côté si la place est libre (l'autre côté sinon).
        public bool TryRoll(float side)
        {
            if (roll == null || !CanAct || !agent.isOnNavMesh) return false;
            var to = player.position - transform.position; to.y = 0f;
            foreach (float s in new[] { side, -side })
            {
                var dir = Vector3.Cross(Vector3.up, to.normalized) * s;
                if (NavMesh.Raycast(agent.nextPosition, agent.nextPosition + dir * roll.distance, out _, NavMesh.AllAreas)) continue;
                way = dir;
                transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, 45f, 0f); // le clip roule en diagonale, vers sa gauche
                Begin(Roll, roll.seconds);
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ rechargement couché

        void OnVolley() { if (++volleys >= prone.volleys) TryProne(); }

        public bool TryProne()
        {
            if (prone == null || !CanAct || PlayerDistance() < prone.minRange) return false;
            for (float a = -20f; a <= 20f; a += 20f) // les jambes ne traversent pas un mur
                if (Physics.Raycast(transform.position + Vector3.up * 0.4f, Quaternion.Euler(0f, a, 0f) * -transform.forward, 1.3f, ~0, QueryTriggerInteraction.Ignore)) return false;
            volleys = 0;
            Begin(Prone, prone.seconds);
            controller.SetProne(true);
            return true;
        }

        // ------------------------------------------------------------------ bloc lancé

        /// Levé quand le bras part, avant le bloc.
        public event System.Action Threw;
        const float ThrowWindup = 0.45f;
        float stuckFor;
        GameObject flying;

        /// Au-dessus de lui et à ciel ouvert : le bloc passe en cloche par-dessus le rebord, même s'il ne le voit pas d'en bas.
        bool Perched => player.position.y - transform.position.y > 1.5f
            && !Physics.Raycast(player.position + Vector3.up * 2.1f, Vector3.up, 4f, ~0, QueryTriggerInteraction.Ignore);

        void DestroyRock() { Destroy(flying.GetComponent<Renderer>().material); Destroy(flying); }

        void TickRock()
        {
            bool stuck = player != null && !health.IsDead && !controller.IsDown && !controller.IsSuppressed && controller.State == EnemyState.Chase
                && controller.MoveSpeed < 0.3f && Vector3.Distance(player.position, transform.position) <= rock.maxRange && (controller.SeesPlayer || Perched);
            stuckFor = stuck ? stuckFor + Time.deltaTime : 0f;
            if (stuckFor < rock.stuck || Time.time < readyAt) return;
            readyAt = Time.time + rock.cooldown;
            StartCoroutine(ThrowRock());
        }

        System.Collections.IEnumerator ThrowRock()
        {
            Threw?.Invoke();
            var to = player.position - transform.position; to.y = 0f;
            if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(to);
            yield return new WaitForSeconds(ThrowWindup);
            if (health.IsDead || controller.IsDown || controller.IsSuppressed || player == null) yield break;
            Vector3 start = transform.position + (Vector3.up * 1.5f + transform.forward * 0.4f) * scale, target = player.position;
            float arch = target.y - transform.position.y > 1.5f ? 12f : 6f;
            flying = GameObject.CreatePrimitive(PrimitiveType.Cube);
            flying.name = "TankRock";
            Destroy(flying.GetComponent<Collider>());
            flying.transform.localScale = new Vector3(0.5f, 0.4f, 0.45f);
            flying.GetComponent<Renderer>().material.color = new Color(0.24f, 0.17f, 0.12f); // roche sombre, lisible en vol
            for (float t = 0f; t < rock.flight; t += Time.deltaTime)
            {
                float k = t / rock.flight;
                flying.transform.SetPositionAndRotation(Vector3.Lerp(start, target, k) + Vector3.up * (arch * k * (1f - k)), Quaternion.Euler(500f * t, 300f * t, 0f));
                yield return null;
            }
            DestroyRock();
            BlastEffect.Spawn(target + Vector3.up * 0.2f, rock.radius * 0.5f);
            if (playerHealth != null && Vector3.Distance(player.position, target) <= rock.radius) playerHealth.TakeDamage(rock.damage * damageMult, target);
        }

        // ------------------------------------------------------------------ frappe au sol

        public bool TrySlam()
        {
            if (slam == null || slam.radius <= 0f || !CanAct || Time.time < readyAt || PlayerDistance() > slam.triggerRange
                || Mathf.Abs(player.position.y - transform.position.y) > 1.6f || controller.State == EnemyState.Idle || !controller.SeesPlayer) return false;
            readyAt = Time.time + slam.cooldown;
            struckAt = Time.time + slam.windup;
            Begin(Slam, slam.windup + slam.recover);
            warning = SlamWarning.Create(transform.position, slam.radius, slam.windup).gameObject;
            return true;
        }

        void Strike()
        {
            hitDone = true;
            BlastEffect.Spawn(transform.position + Vector3.up * 0.2f, slam.radius * 0.6f);
            if (playerHealth == null || PlayerDistance() > slam.radius || Mathf.Abs(player.position.y - transform.position.y) > slam.jumpHeight) return;
            playerHealth.TakeDamage(slam.damage * damageMult, transform.position);
        }

        void Update()
        {
            if (data == null) return;
            if (Current == null) { if (slam != null) TrySlam(); if (rock != null) TickRock(); return; }
            if (health.IsDead || controller.IsDown || controller.IsSuppressed || Time.time >= until) { Finish(); return; }
            float k = (Time.time - started) / Seconds;
            if (Current == Slam && !hitDone && Time.time >= struckAt) Strike();
            else if (Current == Roll)
            {
                controller.SetPosture(k > 0.15f && k < 0.8f ? 0.6f : 1f);
                float push = Mathf.Clamp01(1.25f - Mathf.Abs(k - 0.45f) * 2f); // élan, puis freinage
                if (agent.isOnNavMesh) agent.Move(way * (roll.distance / roll.seconds * push * 1.35f * Time.deltaTime));
            }
        }

        void OnDestroy() { if (warning != null) Destroy(warning); if (flying != null) DestroyRock(); }
    }

    /// Zone rouge au sol, remplie du centre vers le bord : pleine, le coup part.
    public class SlamWarning : MonoBehaviour
    {
        Transform fill;
        float start, seconds, radius;

        public static SlamWarning Create(Vector3 at, float radius, float seconds)
        {
            var self = new GameObject("SlamWarning").AddComponent<SlamWarning>();
            self.transform.position = at;
            self.start = Time.time; self.seconds = seconds; self.radius = radius;
            Disc(self.transform, 0.04f, new Color(1f, 0.12f, 0.05f, 0.28f)).localScale = new Vector3(radius * 2f, 0.01f, radius * 2f);
            self.fill = Disc(self.transform, 0.06f, new Color(1f, 0.25f, 0.05f, 0.45f));
            self.Update();
            return self;
        }

        static Transform Disc(Transform parent, float height, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.up * height;
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = new Material(Shader.Find("Sprites/Default")) { color = color };
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        void Update()
        {
            float k = (Time.time - start) / seconds;
            if (k >= 1f) { Destroy(gameObject); return; }
            fill.localScale = new Vector3(radius * 2f * k, 0.01f, radius * 2f * k);
        }

        void OnDestroy() { foreach (var r in GetComponentsInChildren<Renderer>()) Destroy(r.sharedMaterial); }
    }
}
