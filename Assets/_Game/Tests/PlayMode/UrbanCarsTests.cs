#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    /// Voitures garées d'Urban : solides, explosives, jamais en travers du chemin des ennemis.
    public class UrbanCarsTests
    {
        /// L'écran de fin fige le temps : ne pas le léguer au contrôle suivant.
        [SetUp, TearDown] public void Unfreeze() => Time.timeScale = 1f;

        static IEnumerator Load()
        {
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Urban.unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            var waves = Object.FindAnyObjectByType<WaveManager>();
            float limit = Time.time + 20f;
            while (waves.AliveCount == 0 && Time.time < limit) yield return null;
            Assert.Greater(waves.AliveCount, 0, "aucun ennemi");
        }

        /// À pied, on fait le tour de chaque voiture, et on ne monte sur aucune.
        [UnityTest, Timeout(120000)]
        public IEnumerator Cars_LeaveTheWayFree()
        {
            yield return Load();
            var cars = Object.FindObjectsByType<Wreckable>(FindObjectsInactive.Exclude);
            Assert.GreaterOrEqual(cars.Length, 6, "voitures absentes");
            var start = Object.FindAnyObjectByType<PlayerHealth>().transform.position;
            foreach (var car in cars)
            {
                int sides = 0;
                foreach (var side in new[] { new Vector3(3.2f, 0f, 0f), new Vector3(-3.2f, 0f, 0f), new Vector3(0f, 0f, 1.8f), new Vector3(0f, 0f, -1.8f) })
                {
                    var path = new NavMeshPath();
                    if (NavMesh.SamplePosition(car.transform.TransformPoint(side), out var hit, 0.6f, NavMesh.AllAreas) && NavMesh.CalculatePath(start, hit.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete) sides++;
                }
                Assert.GreaterOrEqual(sides, 2, $"{car.name} : trop peu de côtés accessibles");
                Assert.IsFalse(NavMesh.SamplePosition(car.transform.position + Vector3.up * 1.35f, out _, 0.4f, NavMesh.AllAreas), $"{car.name} : on marche sur le toit");
            }
        }

        /// Caché entre deux voitures du parking, le joueur est rejoint et attaqué par un ennemi qui l'a repéré depuis l'entrée.
        [UnityTest, Timeout(120000)]
        public IEnumerator Enemies_ReachThePlayerBetweenCars()
        {
            yield return Load();
            var health = Object.FindAnyObjectByType<PlayerHealth>();
            var waves = Object.FindAnyObjectByType<WaveManager>();
            var body = health.GetComponent<CharacterController>();
            body.enabled = false; health.transform.position = new Vector3(-25.4f, 0.3f, -9.7f); body.enabled = true;
            foreach (var enemy in waves.Alive) { enemy.GetComponent<NavMeshAgent>().Warp(new Vector3(-19.5f, 0.1f, -2.6f)); break; } // à 9 m, une voiture entre les deux
            bool attacked = false; health.Attacked += _ => attacked = true;
            float closest = float.MaxValue, limit = Time.realtimeSinceStartup + 40f;
            while (!attacked && Time.realtimeSinceStartup < limit)
            {
                health.Heal(1000f);
                foreach (var enemy in waves.Alive) if (enemy != null) closest = Mathf.Min(closest, Vector3.Distance(enemy.transform.position, health.transform.position));
                yield return null;
            }
            Debug.Log($"UrbanCarsTests: attaque={attacked}, ennemi le plus proche a {closest:F1} m");
            Assert.IsTrue(attacked, $"personne n'attaque le joueur (ennemi le plus proche à {closest:F1} m)");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Car_ExplodesAndItsWreckStaysSolid()
        {
            yield return Load();
            var car = Object.FindObjectsByType<Wreckable>(FindObjectsInactive.Exclude)[0];
            car.TakeDamage(1000f);
            float limit = Time.time + 10f;
            while (!car.Exploded && Time.time < limit) yield return null;
            Assert.IsTrue(car.Exploded, "la voiture n'explose pas");
            Assert.IsTrue(Physics.CheckSphere(car.transform.position + Vector3.up * 0.7f, 0.3f), "la carcasse n'arrête plus rien");
        }

        /// Captures en jeu et temps de rendu, à lancer à la main : urban-voitures-avant-*.png sans voitures, -apres-*.png avec.
        [UnityTest, Explicit, Timeout(180000)]
        public IEnumerator Captures()
        {
            yield return Load();
            var cars = Object.FindObjectsByType<Wreckable>(FindObjectsInactive.Exclude);
            string prefix = "tools/work/voitures/urban/" + (cars.Length == 0 ? "avant" : "apres");
            var motor = Object.FindAnyObjectByType<PlayerMotor>();
            Object.FindAnyObjectByType<PlayerViewController>().SetMode(ViewMode.First);
            motor.GetComponent<PowerUpRuntime>().Activate("slowmo", 60f, false);
            var body = motor.GetComponent<CharacterController>();
            var report = new System.Text.StringBuilder();
            foreach (var (name, x, y, tx, ty) in new[] { ("parking", 20.6f, 3.4f, 26f, 10.5f), ("place", 1.5f, -6.5f, 9.6f, 3.2f), ("cour", -26.6f, 3.6f, -27.6f, 13f), ("rue", 7.5f, -16f, 16.4f, -16.9f) })
            {
                body.enabled = false;
                Vector3 at = new Vector3(-x, 0.3f, -y), to = new Vector3(-tx, 0.3f, -ty);
                motor.transform.SetPositionAndRotation(at, Quaternion.LookRotation(to - at));
                body.enabled = true;
                yield return new WaitForSeconds(0.3f);
                var cam = Camera.main;
                var rt = new RenderTexture(1920, 1080, 24);
                var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
                cam.targetTexture = rt;
                foreach (var c in canvases) if (c.isRootCanvas) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = cam.nearClipPlane + 0.01f; }
                yield return null;
                Canvas.ForceUpdateCanvases();
                cam.Render();
                var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply();
                File.WriteAllBytes($"{prefix}-{name}.png", tex.EncodeToPNG());
                var times = new List<double>();
                for (int i = 0; i < 80; i++)
                {
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    cam.Render(); tex.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); // la lecture attend la fin du rendu
                    times.Add(watch.Elapsed.TotalMilliseconds);
                }
                times.Sort();
                report.AppendLine($"{name}: {times[40]:F2} ms (median), {times[8]:F2} ms (10 %)");
                RenderTexture.active = null; cam.targetTexture = null;
                foreach (var c in canvases) if (c.isRootCanvas) c.renderMode = RenderMode.ScreenSpaceOverlay;
                Object.Destroy(rt); Object.Destroy(tex);
            }
            File.WriteAllText(prefix + "-rendu.txt", report.ToString());
        }
    }
}
#endif
