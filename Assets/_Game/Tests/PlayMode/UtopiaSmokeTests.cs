using System.Collections;
using Game.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    public class UtopiaSmokeTests
    {
        const string ScenePath = "Assets/_Game/Scenes/Utopia.unity";

        static IEnumerator LoadUtopiaAndStartFirstWave()
        {
            #if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                ScenePath,
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            #endif
            yield return null;
            yield return null;

            Assert.IsNotNull(GameContext.Instance, "GameContext absent sur Utopia");
            var waves = Object.FindAnyObjectByType<WaveManager>();
            Assert.IsNotNull(waves, "WaveManager absent sur Utopia");

            float timeout = Time.time + 15f;
            while (waves.AliveCount == 0 && Time.time < timeout) yield return null;
            Assert.Greater(waves.AliveCount, 0, "la vague 1 doit spawner sur la NavMesh d'utopia");
        }

        [UnityTest]
        [Timeout(120000)] // la map est lourde (39k colliders) : marge de chargement
        public IEnumerator Utopia_BootstrapsAndWaveOneSpawns()
        {
            yield return LoadUtopiaAndStartFirstWave();
        }

        [UnityTest]
        [Timeout(120000)] // la map est lourde (39k colliders) : marge de chargement
        public IEnumerator Utopia_SpawnedEnemies_CanReachPlayer()
        {
            yield return LoadUtopiaAndStartFirstWave();

            var playerHealth = Object.FindAnyObjectByType<PlayerHealth>();
            Assert.IsNotNull(playerHealth, "PlayerHealth introuvable sur Utopia");
            var playerPos = playerHealth.transform.position;

            foreach (var e in Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))
            {
                var path = new UnityEngine.AI.NavMeshPath();
                bool ok = UnityEngine.AI.NavMesh.CalculatePath(e.transform.position, playerPos,
                    UnityEngine.AI.NavMesh.AllAreas, path) && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
                Assert.IsTrue(ok, $"Ennemi {e.name} injoignable (îlot NavMesh — bug n°5).");
            }
        }

        /// Entrée, deux étages et toit de chacun des huit bâtiments, passerelles, pont et rive est.
        static readonly Vector3[] Places =
        {
            new(15.5f, 0.12f, 33.4f), new(17.1f, 4.12f, 40.8f), new(16.8f, 8.12f, 40.8f), new(19.6f, 12.9f, 39f),
            new(15.5f, 0.12f, 7.4f), new(17.1f, 4.12f, 14.8f), new(16.8f, 8.12f, 14.8f), new(19.6f, 12.9f, 13f),
            new(15.5f, 0.12f, -18.6f), new(17.1f, 4.12f, -11.2f), new(16.8f, 8.12f, -11.2f), new(19.6f, 12.9f, -13f),
            new(15.5f, 0.12f, -44.6f), new(17.1f, 4.12f, -37.2f), new(16.8f, 8.12f, -37.2f), new(19.6f, 12.9f, -39f),
            new(-15.5f, 0.12f, 44.6f), new(-17.1f, 4.12f, 37.2f), new(-16.8f, 8.12f, 37.2f), new(-19.6f, 12.9f, 39f),
            new(-15.5f, 0.12f, 18.6f), new(-17.1f, 4.12f, 11.2f), new(-16.8f, 8.12f, 11.2f), new(-19.6f, 12.9f, 13f),
            new(-15.5f, 0.12f, -7.4f), new(-17.1f, 4.12f, -14.8f), new(-16.8f, 8.12f, -14.8f), new(-19.6f, 12.9f, -13f),
            new(-15.5f, 0.12f, -33.4f), new(-17.1f, 4.12f, -40.8f), new(-16.8f, 8.12f, -40.8f), new(-19.6f, 12.9f, -39f),
            new(20.8f, 12.88f, 0f), new(-20.8f, 12.88f, 0f), new(-5f, 12.88f, -13f), new(-5f, 12.88f, 13f),
            new(-56.7f, 1f, 0f), new(-75f, 0f, -3f),
            new(42f, 5.2f, -3f), new(-45f, 0.03f, 0f), new(0f, 0f, 64f), new(0f, 0f, -76f)
        };

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Utopia_EveryFloorAndRoof_IsReachable()
        {
            yield return LoadUtopiaAndStartFirstWave();
            var player = Object.FindAnyObjectByType<PlayerHealth>().transform.position;
            foreach (var place in Places)
            {
                var path = new UnityEngine.AI.NavMeshPath();
                bool ok = UnityEngine.AI.NavMesh.SamplePosition(player, out var from, 2f, UnityEngine.AI.NavMesh.AllAreas)
                    && UnityEngine.AI.NavMesh.SamplePosition(place, out var hit, 1.2f, UnityEngine.AI.NavMesh.AllAreas)
                    && UnityEngine.AI.NavMesh.CalculatePath(from.position, hit.position, UnityEngine.AI.NavMesh.AllAreas, path)
                    && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
                Assert.IsTrue(ok, $"lieu injoignable : {place}");
            }
        }

        /// Une vague où personne n'a pu apparaître n'est pas gagnée : le compteur montait seul (« vague 69 », 1 kill).
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Utopia_WaveWithoutSpawn_IsRetried_NotWon()
        {
            #if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                ScenePath,
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            #endif
            yield return null;
            yield return null;
            var waves = Object.FindAnyObjectByType<WaveManager>();
            int cleared = 0;
            waves.WaveCleared += _ => cleared++;
            foreach (var point in waves.spawnPoints) point.position += Vector3.up * 5000f;
            yield return new WaitForSeconds(waves.context.database.waveConfig.intermissionSeconds * 2f + 3f);
            Assert.AreEqual(1, waves.CurrentWave);
            Assert.AreEqual(0, cleared);

            foreach (var point in waves.spawnPoints) point.position -= Vector3.up * 5000f;
            yield return new WaitForSeconds(2.5f);
            Assert.Greater(waves.AliveCount, 0, "la vague doit repartir dès que possible");
            Assert.AreEqual(1, waves.CurrentWave);
        }
    }
}
