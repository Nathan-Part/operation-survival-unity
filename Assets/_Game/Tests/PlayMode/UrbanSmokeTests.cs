using System.Collections;
using Game.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    public class UrbanSmokeTests
    {
        const string ScenePath = "Assets/_Game/Scenes/Urban.unity";

        static IEnumerator LoadUrbanAndStartFirstWave()
        {
            #if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                ScenePath,
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            #endif
            yield return null;
            yield return null;

            Assert.IsNotNull(GameContext.Instance, "GameContext absent sur Urban");
            var waves = Object.FindAnyObjectByType<WaveManager>();
            Assert.IsNotNull(waves, "WaveManager absent sur Urban");

            float timeout = Time.time + 15f;
            while (waves.AliveCount == 0 && Time.time < timeout) yield return null;
            Assert.Greater(waves.AliveCount, 0, "la vague 1 doit spawner sur la NavMesh d'urban");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Urban_BootstrapsAndWaveOneSpawns()
        {
            yield return LoadUrbanAndStartFirstWave();
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Urban_SpawnedEnemies_CanReachPlayer()
        {
            yield return LoadUrbanAndStartFirstWave();

            var playerHealth = Object.FindAnyObjectByType<PlayerHealth>();
            Assert.IsNotNull(playerHealth, "PlayerHealth introuvable sur Urban");
            var playerPos = playerHealth.transform.position;

            foreach (var e in Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))
            {
                var path = new UnityEngine.AI.NavMeshPath();
                bool ok = UnityEngine.AI.NavMesh.CalculatePath(e.transform.position, playerPos,
                    UnityEngine.AI.NavMesh.AllAreas, path) && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
                Assert.IsTrue(ok, $"Ennemi {e.name} injoignable (îlot NavMesh — bug n°5).");
            }
        }

        /// Un toit que les ennemis ne peuvent pas atteindre serait une cachette invincible.
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Urban_RoofsWithStairs_AreReachable()
        {
            yield return LoadUrbanAndStartFirstWave();
            var start = Object.FindAnyObjectByType<PlayerHealth>().transform.position;
            foreach (var roof in new[] { new Vector3(-12f, 6.6f, -18f), new Vector3(21f, 3.9f, 9f) })
            {
                var path = new UnityEngine.AI.NavMeshPath();
                bool ok = UnityEngine.AI.NavMesh.SamplePosition(roof, out var hit, 1f, UnityEngine.AI.NavMesh.AllAreas)
                    && UnityEngine.AI.NavMesh.CalculatePath(start, hit.position, UnityEngine.AI.NavMesh.AllAreas, path)
                    && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
                Assert.IsTrue(ok, $"toit {roof} injoignable");
            }
        }
    }
}
