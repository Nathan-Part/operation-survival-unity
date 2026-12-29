using Game.Data;
using UnityEngine;
using UnityEngine.AI;

namespace Game.Runtime
{
    public class EnemySpawner : MonoBehaviour
    {
        public GameContext context;
        public Transform player;

        WaveManager wavesCache;

        const float ReferenceHeight = 1.8f; // modèle web de référence

        public EnemyHealth Spawn(EnemyData data, Vector3 position, int wave)
        {
            if (!NavMesh.SamplePosition(position, out NavMeshHit navHit, 2f, NavMesh.AllAreas))
            {
                Debug.LogWarning($"EnemySpawner: no NavMesh near {position} for '{data.id}' - skipping spawn.");
                return null;
            }

            // Joignabilité : simple avertissement, on spawne quand même (les points de spawn
            // sont validés au bake par les builders ; rejeter ici vidait des vagues entières
            // quand le joueur se tenait sur un îlot NavMesh — playtest 2026-07-10).
            if (player != null)
            {
                var reachPath = new NavMeshPath();
                if (!NavMesh.CalculatePath(navHit.position, player.position, NavMesh.AllAreas, reachPath)
                    || reachPath.status != NavMeshPathStatus.PathComplete)
                    Debug.LogWarning($"EnemySpawner: '{data.id}' chemin incomplet depuis {navHit.position} — il ira au plus proche joignable.");
            }

            var db = context.database;
            var stats = db.enemyCombatConfig.baseStats;
            var difficulty = context.Difficulty;

            var root = new GameObject($"Enemy_{data.id}");
            root.transform.position = navHit.position;

            var agent = root.AddComponent<NavMeshAgent>();
            agent.speed = stats.runSpeed * data.speedMult;
            agent.radius = stats.radius;
            agent.height = ReferenceHeight * data.scale;
            agent.angularSpeed = stats.turnSpeed * 60f;
            agent.Warp(navHit.position); // accroche explicite au NavMesh (position déjà échantillonnée)
            if (!agent.isOnNavMesh)
            {
                Debug.LogWarning($"EnemySpawner: '{data.id}' hors NavMesh après Warp à {navHit.position} — spawn abandonné.");
                Destroy(root);
                return null;
            }

            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.height = ReferenceHeight * data.scale;
            capsule.radius = stats.radius;
            capsule.center = new Vector3(0f, ReferenceHeight * data.scale * 0.5f, 0f);

            var health = root.AddComponent<EnemyHealth>();
            health.Init(data, wave, difficulty.enemyHpMult, db.enemyCombatConfig.hitZones);

            var controller = root.AddComponent<EnemyController>();
            controller.Init(data, db.enemyCombatConfig, player, difficulty);
            controller.Fired += () => AudioKit.Instance?.Play("enemyShot"); // T26 : parité web, son de tir ennemi

            health.Died += _ => controller.EnterDeath();

            root.AddComponent<EnemyActions>().Init(data, db.enemyCombatConfig, controller, player, difficulty.enemyDmgMult);

            if (wavesCache == null) wavesCache = FindAnyObjectByType<WaveManager>();
            var specials = root.AddComponent<EnemySpecials>();
            specials.Init(data, health, wavesCache, player);

            var model = context.ResolveEnemyModel(data);
            if (model != null)
            {
                var visual = Instantiate(model, root.transform);
                visual.transform.localPosition = Vector3.zero; // pivot GLB aux pieds
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = Vector3.one * data.scale;

                // Arme du type (web attachWeaponToEnemy) : la même que celle qu'il lâche en mourant.
                string weaponId = EnemyWeaponDrop.ForEnemy(data);
                var weapon = System.Array.Find(db.weapons, w => w != null && w.id == weaponId);
                var holder = weapon != null ? WeaponHolder.Attach(visual, weapon.ResolveWorldModel(db.placeholders), weapon, data.scale) : null;
                if (holder != null && player != null) holder.AimPoint = () => player.position + Vector3.up * 1.1f;

                var library = db.animationLibrary;
                if (library != null)
                {
                    // Les clips adressent les os par chemin depuis la racine du GLB (« Armature/... ») :
                    // l'Animator doit vivre sur cette racine, on l'ajoute si l'import ne l'a pas fait.
                    var animator = visual.GetComponent<Animator>();
                    if (animator == null) animator = visual.AddComponent<Animator>();
                    var driver = visual.AddComponent<AnimationDriver>();
                    driver.Bind(animator, library);
                    var enemyAnimator = root.AddComponent<EnemyAnimator>();
                    enemyAnimator.Init(controller, driver, holder, library, data);
                }

                if (!data.melee)
                {
                    // flash au bout du canon ; sans arme en main, à hauteur de poitrine
                    var flash = holder != null
                        ? MuzzleFlash.Create(holder.Muzzle, Vector3.zero, 0.25f)
                        : MuzzleFlash.Create(root.transform, new Vector3(0f, ReferenceHeight * data.scale * 0.75f, 0.4f), 0.25f);
                    controller.Fired += flash.Flash;
                }
            }
            else
            {
                var capsule2 = PrimitiveFactory.CreateCapsule("Placeholder", RadarColor(data));
                capsule2.transform.SetParent(root.transform, false);
                capsule2.transform.localPosition = new Vector3(0f, ReferenceHeight * data.scale * 0.5f, 0f); // capsule : pivot au centre
                capsule2.transform.localScale = Vector3.one * (0.9f * data.scale); // capsule Unity = 2 m -> 1.8 m
            }

            return health;
        }

        public static Color RadarColor(EnemyData data)
        {
            string hex = string.IsNullOrEmpty(data.radarColor) ? "#ffb84d" : data.radarColor;
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.red;
        }
    }
}
