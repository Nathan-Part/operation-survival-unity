using System.Collections;
using System.Collections.Generic;
using Game.Data;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    /// Patrouille : arrivé à sa distance d'arrêt, l'ennemi repart vers un autre point.
    public class EnemyPatrolTests
    {
        const float Detect = 30f; // le sol commence à 30 m du joueur (placé à l'origine) : jamais détecté
        readonly List<Object> made = new List<Object>();
        NavMeshDataInstance mesh;

        /// Scène vide : sinon la partie du test précédent continue, le joueur y meurt et l'écran de fin arrête le temps.
        [UnitySetUp]
        public IEnumerator EmptyScene()
        {
            var empty = SceneManager.CreateScene("Patrouille" + Time.frameCount);
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene != empty && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            }
            Time.timeScale = 1f;
            Random.InitState(7);
        }

        [TearDown]
        public void Clean()
        {
            foreach (var o in made) if (o != null) Object.DestroyImmediate(o);
            made.Clear();
            mesh.Remove();
        }

        void Ground(params Bounds[] slabs)
        {
            var sources = new List<NavMeshBuildSource>();
            foreach (var b in slabs)
                sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, size = b.size, transform = Matrix4x4.Translate(b.center), area = 0 });
            var data = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0), sources, new Bounds(new Vector3(1000f, 0f, 0f), new Vector3(400f, 20f, 400f)), Vector3.zero, Quaternion.identity);
            made.Add(data);
            mesh = NavMesh.AddNavMeshData(data);
        }

        /// Loin de toute scène déjà chargée (x = 1000).
        static Bounds Slab(float x, float z, float width, float depth) => new Bounds(new Vector3(1000f + x, -0.5f, z), new Vector3(width, 1f, depth));

        NavMeshAgent Spawn(bool melee, Vector3 at, out EnemyController enemy)
        {
            var player = new GameObject("Joueur"); player.transform.position = new Vector3(1000f, 0f, 0f);
            var data = ScriptableObject.CreateInstance<EnemyData>();
            data.id = "test"; data.melee = melee; data.speedMult = 1f; data.damageMult = 1f; data.burst = 1;
            var combat = ScriptableObject.CreateInstance<EnemyCombatConfig>();
            combat.baseStats = new EnemyBaseStats { walkSpeed = 8f, runSpeed = 8f, turnSpeed = 8f, shootRange = 9f, fireCooldown = 1f, detectRadius = Detect, loseRadius = 40f, loseTime = 3f, meleeRange = 2f, meleeCooldown = 1f };
            var go = new GameObject("Ennemi"); go.transform.position = at + new Vector3(1000f, 0f, 0f);
            made.AddRange(new Object[] { player, data, combat, go });
            var agent = go.AddComponent<NavMeshAgent>(); agent.acceleration = 40f;
            enemy = go.AddComponent<EnemyController>();
            enemy.Init(data, combat, player.transform, new DifficultySettings { enemyHpMult = 1f, enemyDmgMult = 1f, moneyMult = 1f });
            Assert.IsTrue(agent.isOnNavMesh, "ennemi hors navigation");
            return agent;
        }

        /// Distance parcourue et arrêt le plus long, en patrouille du début à la fin.
        static IEnumerator Watch(NavMeshAgent agent, EnemyController enemy, float seconds, System.Action<float, float> done)
        {
            float travelled = 0f, still = 0f, longest = 0f, end = Time.time + seconds;
            var last = agent.transform.position;
            while (Time.time < end)
            {
                yield return null;
                Assert.AreNotEqual(0f, Time.timeScale, $"temps arrêté pendant l'essai (scène {SceneManager.GetActiveScene().name})");
                Assert.AreEqual(EnemyState.Idle, enemy.State, "le joueur ne doit pas être détecté");
                float step = Vector3.Distance(last, agent.transform.position);
                last = agent.transform.position;
                travelled += step;
                still = agent.velocity.magnitude > 0.1f ? 0f : still + Time.deltaTime;
                longest = Mathf.Max(longest, still);
            }
            done(travelled, longest);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Shooter_PicksANewPointAfterStopping([Values(false, true)] bool melee)
        {
            Ground(Slab(0f, 50.5f, 60f, 40f));
            var agent = Spawn(melee, new Vector3(0f, 0f, 62f), out var enemy);
            float travelled = 0f, longest = 0f;
            yield return Watch(agent, enemy, 15f, (t, l) => { travelled = t; longest = l; });
            Assert.Less(longest, 2f, $"planté après son arrêt (distance d'arrêt {agent.stoppingDistance} m, parcouru {travelled:F0} m)");
            Assert.Greater(travelled, 45f, "il ne patrouille presque pas");
        }

        /// Points de l'autre côté d'un vide : le chemin s'arrête au bord, il doit quand même en choisir d'autres.
        [UnityTest, Timeout(60000)]
        public IEnumerator UnreachablePoint_DoesNotFreezeThePatrol()
        {
            Ground(Slab(0f, 34f, 60f, 7f), Slab(0f, 58f, 60f, 16f));
            var agent = Spawn(false, new Vector3(0f, 0f, 62f), out var enemy);
            var seen = new HashSet<Vector3>();
            bool partial = false;
            float end = Time.time + 12f;
            while (Time.time < end)
            {
                yield return null;
                Assert.AreEqual(EnemyState.Idle, enemy.State);
                if (agent.pathPending) continue;
                partial |= agent.pathStatus == NavMeshPathStatus.PathPartial;
                seen.Add(agent.destination);
            }
            Assert.IsTrue(partial, "le cas testé doit donner un chemin partiel");
            Assert.GreaterOrEqual(seen.Count, 3, "bloqué sur un point inaccessible");
        }
    }
}
