#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Data;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    /// À lancer à la main : temps de rendu avec 20 ennemis animés, map du jeu et scène d'essai à tour de rôle, puis vague 1 dans l'essai.
    /// bash tools/unity.sh test PlayMode Game.Runtime.PlayTests.OrionEssaiPerf → tools/work/orion/hd/perf.txt
    [Explicit]
    public class OrionEssaiPerf
    {
        const string Essai = "Assets/_Game/Scenes/Orion_Essai.unity";

        /// Blender (x, y, z) → Unity, comme OrionSceneBuilder.
        static Vector3 At(float x, float y, float z) => new Vector3(-x, z, -y);

        static IEnumerator Load(string path)
        {
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(path,
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
        }

        [UnityTest, Order(1), Timeout(900000)]
        public IEnumerator Compare()
        {
            var db = UnityEditor.AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            var enemies = db.enemies.Where(e => e != null).ToArray();
            var views = new (string name, Vector3 from, Vector3 to)[]
            {
                ("labo", At(-30.9f, 5.5f, 1.65f), At(-42.5f, 5f, 1.75f)), ("controle", At(30.6f, -7.3f, 1.75f), At(42f, -7.3f, 1.95f)),
                ("entrepot", At(27.5f, -27f, 1.8f), At(15.6f, -21.4f, 2.4f)), ("hangar", At(25.9f, 9.9f, 1.75f), At(37f, 16f, 1.4f)),
                ("galerie", At(0.3f, -31.1f, 1.7f), At(0f, -18f, 1.7f)), ("recherche", At(-24.2f, 18.4f, 1.8f), At(-15f, 25f, 2f)),
                ("admin", At(-30.4f, -21.8f, 1.8f), At(-42f, -11.4f, 1.4f)), ("annexe", At(15f, 19.3f, 1.8f), At(17.2f, 29f, 1.7f)), ("place", At(-2f, -13f, 1.8f), At(20f, 6f, 2f)),
            };
            string report = $"{SystemInfo.graphicsDeviceName}, 1920 x 1080, 20 ennemis animés, ms par image\n";
            foreach (string path in new[] { "Assets/_Game/Scenes/Orion.unity", Essai, "Assets/_Game/Scenes/Orion.unity", Essai })
            {
                yield return Load(path);
                Object.FindAnyObjectByType<WaveManager>().enabled = false;
                var cam = new GameObject("Mesure").AddComponent<Camera>(); cam.CopyFrom(Camera.main); cam.enabled = false; cam.cullingMask = ~0; cam.fieldOfView = 60f;
                foreach (var (name, from, to) in views)
                {
                    cam.transform.position = from; cam.transform.LookAt(to);
                    var flat = Quaternion.LookRotation(Vector3.ProjectOnPlane(to - from, Vector3.up));
                    var actors = new List<GameObject>();
                    for (int i = 0; i < 20; i++)
                    {
                        var e = enemies[i % enemies.Length];
                        var go = Object.Instantiate(e.modelPrefab != null ? e.modelPrefab : db.placeholders.GetEnemyPlaceholder(), from + flat * new Vector3((i % 5 - 2) * 1.2f, 0f, 3f + i / 5 * 1.7f), flat * Quaternion.Euler(0f, 180f, 0f));
                        go.transform.position = new Vector3(go.transform.position.x, 0.02f, go.transform.position.z);
                        go.transform.localScale = Vector3.one * e.scale;
                        foreach (var skin in go.GetComponentsInChildren<SkinnedMeshRenderer>()) skin.updateWhenOffscreen = true;
                        actors.Add(go);
                    }
                    float with = 0f, without = 0f; const int samples = 40;
                    for (int i = -5; i < samples; i++)
                    {
                        for (int k = 0; k < actors.Count; k++) { actors[k].SetActive(true); db.animationLibrary.run.SampleAnimation(actors[k], Mathf.Repeat(k * 0.13f + i * 0.033f + 1f, db.animationLibrary.run.length)); }
                        yield return null; float a = Clock(cam);
                        foreach (var go in actors) go.SetActive(false);
                        yield return null; float b = Clock(cam);
                        if (i >= 0) { with += a; without += b; }
                    }
                    foreach (var go in actors) Object.Destroy(go);
                    report += $"{Path.GetFileNameWithoutExtension(path)} {name} : {with / samples:0.0} avec, {without / samples:0.0} sans\n";
                }
            }
            File.WriteAllText("tools/work/orion/hd/perf.txt", report); Debug.Log(report);
        }

        static float Clock(Camera cam)
        {
            var rt = RenderTexture.GetTemporary(1920, 1080, 24); var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 2; i++)
            {
                cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
                pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null;
            }
            float ms = (float)clock.Elapsed.TotalMilliseconds / 2f;
            cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.Destroy(pixel);
            return ms;
        }

        [UnityTest, Order(2), Timeout(180000)]
        public IEnumerator WaveOneReachesEveryRoom()
        {
            yield return Load(Essai);
            var waves = Object.FindAnyObjectByType<WaveManager>(); float timeout = Time.time + 15f;
            while (waves.AliveCount == 0 && Time.time < timeout) yield return null;
            Assert.Greater(waves.AliveCount, 0, "aucun ennemi en vague 1");
            var rooms = new (string name, Vector3 at)[]
            {
                ("labo", At(-34f, 9.8f, 0f)), ("controle", At(36f, -7.3f, 0f)), ("entrepot", At(23f, -23.5f, 0f)), ("mezzanine", At(15f, -26.8f, 3.2f)), ("hangar", At(29f, 11f, 0f)),
                ("galerie", At(0f, -24f, 0f)), ("galerie ouest", At(-6f, -24.2f, 0f)), ("galerie est", At(6f, -24.2f, 0f)), ("recherche", At(-22f, 23.5f, 0f)), ("salle securisee", At(-18f, 29.4f, 0f)), ("admin", At(-34.2f, -16.6f, 0f)), ("annexe", At(16.5f, 25f, 0f)),
            };
            foreach (var enemy in Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))
                foreach (var (name, at) in rooms)
                {
                    var path = new NavMeshPath();
                    Assert.IsTrue(NavMesh.SamplePosition(at, out var hit, 1.2f, NavMesh.AllAreas), $"pas de sol praticable : {name}");
                    Assert.IsTrue(NavMesh.CalculatePath(enemy.transform.position, hit.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete, $"{enemy.name} ne rejoint pas {name}");
                }
        }
    }
}
#endif
