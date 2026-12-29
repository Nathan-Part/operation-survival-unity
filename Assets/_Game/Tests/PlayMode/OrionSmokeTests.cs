using System.Collections;
using Game.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    public class OrionSmokeTests
    {
        const string ScenePath = "Assets/_Game/Scenes/Orion.unity";

        static IEnumerator LoadOrionAndStartFirstWave()
        {
            #if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                ScenePath,
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            #endif
            yield return null;
            yield return null;

            Assert.IsNotNull(GameContext.Instance, "GameContext absent sur Orion");
            var waves = Object.FindAnyObjectByType<WaveManager>();
            Assert.IsNotNull(waves, "WaveManager absent sur Orion");

            float timeout = Time.time + 15f;
            while (waves.AliveCount == 0 && Time.time < timeout) yield return null;
            Assert.Greater(waves.AliveCount, 0, "la vague 1 doit spawner sur la NavMesh d'orion");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Orion_BootstrapsAndWaveOneSpawns()
        {
            yield return LoadOrionAndStartFirstWave();
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Orion_SpawnedEnemies_CanReachPlayer()
        {
            yield return LoadOrionAndStartFirstWave();

            var playerHealth = Object.FindAnyObjectByType<PlayerHealth>();
            Assert.IsNotNull(playerHealth, "PlayerHealth introuvable sur Orion");
            var playerPos = playerHealth.transform.position;

            foreach (var e in Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))
            {
                var path = new UnityEngine.AI.NavMeshPath();
                bool ok = UnityEngine.AI.NavMesh.CalculatePath(e.transform.position, playerPos,
                    UnityEngine.AI.NavMesh.AllAreas, path) && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
                Assert.IsTrue(ok, $"Ennemi {e.name} injoignable (îlot NavMesh — bug n°5).");
            }
        }

        /// Blender (x, y, z) → Unity, comme OrionSceneBuilder.
        static Vector3 At(float x, float y, float z) => new Vector3(-x, z, -y);

        static bool Reachable(Vector3 start, Vector3 target, out Vector3 found)
        {
            var path = new UnityEngine.AI.NavMeshPath();
            bool ok = UnityEngine.AI.NavMesh.SamplePosition(target, out var hit, 0.9f, UnityEngine.AI.NavMesh.AllAreas)
                && UnityEngine.AI.NavMesh.CalculatePath(start, hit.position, UnityEngine.AI.NavMesh.AllAreas, path)
                && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
            found = hit.position;
            return ok;
        }

        /// Tous les bâtiments sont ouverts : au moins deux portes franchissables chacun, sinon la pièce devient un piège.
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Orion_EveryBuilding_HasTwoOpenDoors()
        {
            yield return LoadOrionAndStartFirstWave();
            var start = Object.FindAnyObjectByType<PlayerHealth>().transform.position;
            var doors = new (string building, float x, float y, float inX, float inY)[]
            {
                ("A-01", -29f, -13.4f, -1f, 0f),
                ("A-01", -39.4f, -8f, 0f, -1f),
                ("A-01", -46f, -15.8f, 1f, 0f),
                ("A-02", -30f, 7.7f, -1f, 0f),
                ("A-02", -39.4f, 1f, 0f, 1f),
                ("A-02", -41.6f, 14.4f, 0f, -1f),
                ("A-03", -18f, 17f, 0f, 1f),
                ("A-03", -7f, 23.2f, -1f, 0f),
                ("A-03", -14.2f, 30.5f, 0f, -1f),
                ("Annexe", 21f, 24.5f, -1f, 0f),
                ("Annexe", 12f, 24.6f, 1f, 0f),
                ("B-01", 30f, -7.4f, 1f, 0f),
                ("B-01", 38.7f, -1f, 0f, -1f),
                ("B-02", 24.5f, 13.2f, 1f, 0f),
                ("B-02", 32.3f, 7f, 0f, 1f),
                ("B-02", 29.4f, 20.6f, 0f, -1f),
                ("C-01", 0f, -30.4f, 0f, 1f),
                ("C-01", 0f, -18f, 0f, -1f),
                ("C-01", 8.5f, -24.2f, -1f, 0f),
                ("C-01", -8.5f, -24.2f, 1f, 0f),
                ("C-02", 18.3f, -17f, 0f, -1f),
                ("C-02", 12.5f, -24.2f, 1f, 0f),
                ("C-02", 28.5f, -26.7f, -1f, 0f),
            };
            var open = new System.Collections.Generic.Dictionary<string, int>();
            foreach (var (building, x, y, inX, inY) in doors)
            {
                bool ok = Reachable(start, At(x - inX * 1.3f, y - inY * 1.3f, 0f), out var outside) & Reachable(start, At(x + inX * 1.3f, y + inY * 1.3f, 0f), out var inside);
                ok &= !UnityEngine.AI.NavMesh.Raycast(outside, inside, out _, UnityEngine.AI.NavMesh.AllAreas);
                open[building] = (open.TryGetValue(building, out int n) ? n : 0) + (ok ? 1 : 0);
            }
            Assert.AreEqual(8, open.Count);
            foreach (var pair in open) Assert.GreaterOrEqual(pair.Value, 2, $"{pair.Key} : {pair.Value} porte(s) franchissable(s)");
        }

        /// Un toit que les ennemis ne peuvent pas atteindre serait une cachette invincible.
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Orion_HighGround_IsReachable()
        {
            yield return LoadOrionAndStartFirstWave();
            var start = Object.FindAnyObjectByType<PlayerHealth>().transform.position;
            foreach (var (name, at) in new[]
            {
                ("toit A-01", At(-39.4f, -11f, 4.4f)),
                ("toit A-02", At(-39.4f, 5f, 4.4f)),
                ("toit A-03", At(-25.4f, 20f, 4.4f)),
                ("toit annexe", At(16.5f, 22f, 4.4f)),
                ("toit B-01", At(34.5f, -9f, 4.4f)),
                ("toit B-02", At(33f, 13f, 4.4f)),
                ("passerelle nord", At(5f, 24f, 4.4f)),
                ("mezzanine C-02", At(15f, -26.8f, 3.2f)),
                ("héliport", At(57.4f, 13.6f, 1.2f)),
            })
                Assert.IsTrue(Reachable(start, at, out _), $"{name} injoignable");
        }

        /// Les véhicules doivent pouvoir partir et rouler : aucun baril explosif sur les rues ni sur leurs départs.
        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Orion_Barrels_StayOffTheRoads()
        {
            yield return LoadOrionAndStartFirstWave();
            var barrels = Object.FindObjectsByType<ExplosiveBarrel>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(barrels.Length, 6, "barils de la vague 1");
            foreach (var barrel in barrels)
                Assert.IsFalse(BarrelFreeRoad.Contains(barrel.transform.position), $"baril sur une rue : {barrel.transform.position}");
            foreach (string spawn in new[] { "VehicleSpawn_R79", "VehicleSpawn_HX47" })
                Assert.IsTrue(BarrelFreeRoad.Contains(GameObject.Find(spawn).transform.position), $"{spawn} non protégé");
        }
    }
}
