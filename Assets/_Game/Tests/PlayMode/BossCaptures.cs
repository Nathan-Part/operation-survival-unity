#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using Game.Data;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    /// À lancer à la main : le vrai Boss du jeu (arme, animations, IA) dans la map Urban, comparé à l'ancien modèle
    /// s'il est présent dans Assets/_Game/Art/TmpBoss/enemie-boss-ancien.glb → tools/work/cap/boss-jeu-*.png
    [Explicit]
    public class BossCaptures
    {
        const string Out = "tools/work/cap";

        [UnityTest, Timeout(180000)]
        public IEnumerator Urban()
        {
            Directory.CreateDirectory(Out);
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Urban.unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            var context = Object.FindAnyObjectByType<GameContext>();
            var spawner = Object.FindAnyObjectByType<EnemySpawner>();
            var player = Object.FindAnyObjectByType<PlayerMotor>().transform;
            Object.FindAnyObjectByType<PlayerHealth>().invincible = true;
            Object.FindAnyObjectByType<WaveManager>().StopWaves(); Object.FindAnyObjectByType<WaveManager>().enabled = false;
            foreach (var e in Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None)) Object.Destroy(e.gameObject);
            foreach (var r in player.GetComponentsInChildren<Renderer>()) r.enabled = false;
            Vector3 origin = player.position; Quaternion facing = player.rotation;
            var cam = new GameObject("PhotoCam").AddComponent<Camera>();
            cam.CopyFrom(Camera.main); cam.enabled = false; cam.cullingMask = ~0; cam.nearClipPlane = 0.05f; cam.fieldOfView = 45f;

            var boss = context.database.enemies.First(e => e != null && e.id == "boss");
            var old = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/TmpBoss/enemie-boss-ancien.glb");
            string report = $"{SystemInfo.graphicsDeviceName}, rendu 1080p\n";
            float empty = Time(cam, 60);
            foreach (var (name, model) in new[] { ("ancien", old), ("nouveau", boss.modelPrefab) })
            {
                if (model == null) continue;
                var data = Object.Instantiate(boss); data.modelPrefab = model; data.id = "boss";
                var health = spawner.Spawn(data, origin + facing * new Vector3(0f, 0f, 11f), 5);
                Assert.IsNotNull(health, name);
                var controller = health.GetComponent<EnemyController>();
                var skin = health.GetComponentInChildren<SkinnedMeshRenderer>(); skin.updateWhenOffscreen = true;
                Vector3 last = Vector3.zero;
                void Look(float side, float height, float distance, float aim)
                {
                    var t = health.transform; Vector3 to = Vector3.ProjectOnPlane(origin - t.position, Vector3.up).normalized;
                    cam.transform.position = t.position + Quaternion.Euler(0f, side, 0f) * to * distance + Vector3.up * height;
                    cam.transform.LookAt(t.position + Vector3.up * aim);
                }
                for (float t = 0f; t < 1.1f; t += UnityEngine.Time.deltaTime) yield return null;
                Look(25f, 1.5f, 6f, 1.7f); Shot(cam, $"boss-jeu-{name}-approche");
                float limit = 0f;
                while (controller.State != EnemyState.Attack && (limit += UnityEngine.Time.deltaTime) < 12f) yield return null;
                for (float t = 0f; t < 0.8f; t += UnityEngine.Time.deltaTime) yield return null;
                Look(35f, 1.6f, 5.5f, 1.7f); Shot(cam, $"boss-jeu-{name}-tir");
                Look(30f, 2.9f, 2.4f, 2.9f); Shot(cam, $"boss-jeu-{name}-tete");
                Look(-60f, 1.9f, 3f, 2f); Shot(cam, $"boss-jeu-{name}-arme");
                Look(0f, 1.6f, 5f, 1.6f);
                float with = Time(cam, 60); skin.enabled = false; float without = Time(cam, 60); skin.enabled = true;
                with = (with + Time(cam, 60)) / 2f;
                report += $"{name} : état {controller.State}, {skin.sharedMesh.triangles.Length / 3} triangles, coût du modèle {with - without:0.00} ms (image {with:0.00} ms, sans lui {without:0.00})\n";
                // Pose libre, arme baissée : marche et course jouées par le vrai pilote d'animation, à l'écart de la grille.
                var stage = Object.Instantiate(health.gameObject.GetComponentInChildren<AnimationDriver>().gameObject);
                foreach (var b in stage.GetComponentsInChildren<MonoBehaviour>()) Object.DestroyImmediate(b);
                foreach (var tr in stage.GetComponentsInChildren<Transform>(true)) if (tr != null && tr.name == "WeaponMount") Object.DestroyImmediate(tr.gameObject);
                var hidden = health.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray(); foreach (var r in hidden) r.enabled = false;
                stage.transform.SetPositionAndRotation(origin + facing * new Vector3(0f, 0f, 5f), facing * Quaternion.Euler(0f, 180f, 0f));
                if (Physics.Raycast(stage.transform.position + Vector3.up * 2f, Vector3.down, out var floor, 10f)) stage.transform.position = floor.point;
                var weapon = System.Array.Find(context.database.weapons, w => w != null && w.id == EnemyWeaponDrop.ForEnemy(data));
                WeaponHolder.Attach(stage, weapon.ResolveWorldModel(context.database.placeholders), weapon, data.scale);
                var driver = stage.AddComponent<AnimationDriver>(); driver.Bind(stage.GetComponent<Animator>(), context.database.animationLibrary);
                stage.GetComponentInChildren<SkinnedMeshRenderer>().updateWhenOffscreen = true;
                void Turn(float side, float height, float distance, float aim)
                {
                    cam.transform.position = stage.transform.position + Quaternion.Euler(0f, side, 0f) * stage.transform.forward * distance + Vector3.up * height;
                    cam.transform.LookAt(stage.transform.position + Vector3.up * aim);
                }
                foreach (var (role, label, wait) in new[] { (AnimRole.Walk, "marche", 0.45f), (AnimRole.Run, "course", 0.4f) })
                {
                    driver.Play(role, 0f);
                    for (float t = 0f; t < wait; t += UnityEngine.Time.deltaTime) yield return null;
                    Turn(25f, 1.7f, 4.6f, 1.6f); Shot(cam, $"boss-jeu-{name}-{label}");
                    if (role == AnimRole.Run) continue;
                    Turn(8f, 2.9f, 1.9f, 2.95f); Shot(cam, $"boss-jeu-{name}-visage");
                    Turn(80f, 2.9f, 1.9f, 2.95f); Shot(cam, $"boss-jeu-{name}-profil");
                    Turn(170f, 1.9f, 4.4f, 1.65f); Shot(cam, $"boss-jeu-{name}-dos");
                }
                Object.Destroy(stage);
                foreach (var r in hidden) if (r != null) r.enabled = true;
                health.Kill();
                for (float t = 0f; t < 3.2f; t += UnityEngine.Time.deltaTime) yield return null;
                if (health != null) { Look(40f, 3f, 5f, 0.4f); Shot(cam, $"boss-jeu-{name}-mort"); Object.Destroy(health.gameObject); }
                yield return null;
            }
            report += $"map seule {empty:0.00} ms\n";
            File.WriteAllText($"{Out}/boss-jeu-perf.txt", report); Debug.Log(report);
        }

        static float Time(Camera cam, int count)
        {
            var rt = RenderTexture.GetTemporary(1920, 1080, 24); var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < count; i++)
            {
                cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
                pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null;
            }
            float ms = (float)clock.Elapsed.TotalMilliseconds / count;
            cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.Destroy(pixel);
            return ms;
        }

        static void Shot(Camera cam, string name)
        {
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply();
            RenderTexture.active = null; cam.targetTexture = null;
            File.WriteAllBytes($"{Out}/{name}.png", tex.EncodeToPNG());
            Object.Destroy(rt); Object.Destroy(tex);
        }
    }
}
#endif
