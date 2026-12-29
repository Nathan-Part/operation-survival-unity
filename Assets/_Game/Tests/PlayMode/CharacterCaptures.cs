#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Data;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    /// À lancer à la main : tous les ennemis et les trois héros animés dans la vraie map Urban, avec le temps de rendu mesuré.
    /// bash tools/unity.sh test PlayMode Game.Runtime.PlayTests.CharacterCaptures → tools/work/cap/jeu-persos-*.png et jeu-persos-perf.txt
    [Explicit]
    public class CharacterCaptures
    {
        const string Out = "tools/work/cap";

        [UnityTest, Timeout(180000)]
        public IEnumerator Urban()
        {
            Directory.CreateDirectory(Out);
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Urban.unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            var db = UnityEditor.AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            var player = Object.FindAnyObjectByType<PlayerMotor>().transform;
            Vector3 origin = player.position; Quaternion facing = player.rotation;
            var main = Camera.main;
            var cam = new GameObject("PhotoCam").AddComponent<Camera>();
            cam.CopyFrom(main); cam.enabled = false; cam.cullingMask = ~0; cam.nearClipPlane = 0.05f;
            foreach (var body in player.GetComponentsInChildren<Renderer>()) body.enabled = false;
            Object.FindAnyObjectByType<WaveManager>().enabled = false;

            var actors = new List<(GameObject go, float t)>();
            GameObject Put(GameObject model, float scale, Vector3 local, float yaw)
            {
                var go = Object.Instantiate(model, origin + facing * local, facing * Quaternion.Euler(0f, 180f + yaw, 0f));
                if (Physics.Raycast(go.transform.position + Vector3.up * 3f, Vector3.down, out var hit, 10f)) go.transform.position = hit.point;
                go.transform.localScale = Vector3.one * scale;
                foreach (var s in go.GetComponentsInChildren<SkinnedMeshRenderer>()) s.updateWhenOffscreen = true;
                actors.Add((go, actors.Count * 0.13f));
                return go;
            }
            IEnumerator Frames(int n, AnimationClip clip)
            {
                for (int i = 0; i < n; i++)
                {
                    foreach (var (go, t) in actors) if (go != null) clip.SampleAnimation(go, Mathf.Repeat(t + i * 0.033f, clip.length));
                    yield return null;
                }
            }
            void Look(Vector3 from, Vector3 at) { cam.transform.position = origin + facing * from; cam.transform.LookAt(origin + facing * at); }

            var heroes = db.characters.Where(c => c != null).ToArray();
            for (int i = 0; i < heroes.Length; i++) Put(heroes[i].ResolveModel(db.placeholders), 1f, new Vector3((i - 1) * 1.25f, 0f, 3.6f), 0f);
            yield return Frames(4, db.animationLibrary.idle);
            Look(new Vector3(0f, 0.6f, 0f), new Vector3(0f, 0.05f, 3.6f)); Shot(cam, "jeu-persos-heros");
            foreach (var a in actors) a.go.transform.Rotate(0f, 180f, 0f);
            yield return null; Shot(cam, "jeu-persos-heros-dos");
            foreach (var a in actors) Object.Destroy(a.go);
            actors.Clear(); yield return null;

            var empty = Time(cam, 40);
            var enemies = db.enemies.Where(e => e != null).ToArray();
            for (int i = 0; i < 20; i++)
            {
                var e = enemies[i % enemies.Length];
                Put(e.modelPrefab != null ? e.modelPrefab : db.placeholders.GetEnemyPlaceholder(), e.scale, new Vector3((i % 7 - 3) * 1.5f, 0f, 5.5f + i / 7 * 1.9f), 0f);
            }
            yield return Frames(6, db.animationLibrary.run);
            Look(new Vector3(0f, 1.5f, -0.5f), new Vector3(0f, 0.1f, 7f)); Shot(cam, "jeu-persos-vague");
            // Lots comparés dans la même séance, à tour de rôle (la charge du PC pèse alors pareil sur chacun) : modèles du jeu,
            // plus tout dossier provisoire Assets/_Game/Art/TmpPerf-* contenant des enemie-<id>.glb.
            var sets = new List<(string name, List<(GameObject go, float t)> actors)> { ("jeu", new List<(GameObject go, float t)>(actors)) };
            foreach (var dir in Directory.GetDirectories("Assets/_Game/Art", "TmpPerf-*"))
            {
                actors.Clear();
                for (int i = 0; i < 20; i++)
                {
                    var e = enemies[i % enemies.Length];
                    var model = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"{dir.Replace('\\', '/')}/enemie-{e.id}.glb");
                    if (model != null) Put(model, e.scale, new Vector3((i % 7 - 3) * 1.5f, 0f, 5.5f + i / 7 * 1.9f), 0f);
                }
                sets.Add((Path.GetFileName(dir), new List<(GameObject go, float t)>(actors)));
            }
            var total = new float[sets.Count + 1]; const int samples = 60;
            for (int i = 0; i < samples; i++)
                for (int k = 0; k <= sets.Count; k++)
                {
                    actors.Clear();
                    for (int o = 0; o < sets.Count; o++) foreach (var a in sets[o].actors) a.go.SetActive(o == k);
                    if (k < sets.Count) actors.AddRange(sets[k].actors);
                    yield return Frames(1, db.animationLibrary.run); total[k] += Time(cam, 2);
                }
            string line = $"{SystemInfo.graphicsDeviceName}, rendu 1080p : map seule {total[sets.Count] / samples:0.00} ms (premier relevé {empty:0.00})\n";
            for (int k = 0; k < sets.Count; k++)
            {
                var skins = sets[k].actors.SelectMany(a => a.go.GetComponentsInChildren<SkinnedMeshRenderer>(true)).ToArray();
                line += $"{sets[k].name} : {sets[k].actors.Count} ennemis {total[k] / samples:0.00} ms, {skins.Sum(s => s.sharedMesh.triangles.Length / 3)} triangles, textures {Megabytes(skins.SelectMany(s => s.sharedMaterials))} Mo\n";
            }
            line += $"textures des héros : {string.Join(", ", heroes.Select(h => $"{h.id} {Megabytes(h.ResolveModel(db.placeholders).GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials))} Mo"))}\n";
            File.WriteAllText($"{Out}/jeu-persos-perf.txt", line); Debug.Log(line);
        }

        static long Megabytes(IEnumerable<Material> materials) => materials.Where(m => m != null).Distinct()
            .SelectMany(m => m.GetTexturePropertyNames().Select(m.GetTexture)).Where(t => t != null).Distinct()
            .Sum(t => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t)) / 1048576;

        /// Temps moyen d'un rendu complet, processeur graphique compris (la lecture d'un pixel force l'attente).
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
