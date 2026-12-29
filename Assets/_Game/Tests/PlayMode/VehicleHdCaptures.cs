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
    /// Véhicules face aux photos, en qualité PC et mobile, et coût par image (à lancer à la main, jamais dans la suite) :
    /// bash tools/unity.sh test PlayMode Game.Runtime.PlayTests.VehicleHdCaptures.Car
    /// → tools/work/vehicules/hd/jeu/<étiquette>-*.jpg ; l'étiquette est lue dans hd/etiquette.txt.
    [Explicit]
    public partial class VehicleHdCaptures
    {
        const string Out = "tools/work/vehicules/hd/jeu/";
        const string Art = "Assets/_Game/Art/Vehicles/";

        /// Repère du modèle : x vers l'avant, y à gauche, z en haut, comme les scripts Blender. `focal` en largeurs d'image.
        struct View { public string name; public Vector3 eye, dir; public float focal; }

        static View From(string name, float x, float y, float z, float yaw, float pitch, float focal) => new View
        {
            name = name, eye = new Vector3(x, y, z), focal = focal,
            dir = new Vector3(Mathf.Cos(yaw) * Mathf.Cos(pitch), Mathf.Sin(yaw) * Mathf.Cos(pitch), Mathf.Sin(pitch))
        };
        static View Toward(string name, Vector3 eye, Vector3 at, float focal) => new View { name = name, eye = eye, dir = (at - eye).normalized, focal = focal };

        static readonly View[] CarViews =
        {
            From("avant", 13.953f, 9.361f, 1.380f, -2.5396f, -0.0340f, 2.943f),
            From("arriere", -15.145f, -6.094f, 1.207f, 0.4025f, -0.0224f, 3.009f),
            Toward("20m", new Vector3(15f, 13f, 1.7f), new Vector3(0f, 0f, 0.9f), 0.9f),
            Toward("faisceaux", new Vector3(-7f, 3.5f, 3.2f), new Vector3(7f, 0f, 0.3f), 0.8f),
            Toward("20m-arriere", new Vector3(-17f, -10f, 1.7f), new Vector3(0f, 0f, 0.9f), 0.9f)
        };

        static Vector3 Map(Vector3 p) => new Vector3(-p.y, p.z, p.x);

        [UnityTest, Timeout(900000)]
        public IEnumerator Car()
        {
            Assert.IsNotNull(MetaProgress.PathOverride, "jamais la vraie sauvegarde");
            Directory.CreateDirectory(Out);
            var pipeline = QualitySettings.renderPipeline;
            var report = new List<string>();
            foreach (string map in File.Exists(Out + "../carte.txt") ? new[] { File.ReadAllText(Out + "../carte.txt").Trim() } : new[] { "Orion", "Urban" })
            {
                Time.timeScale = 1f;
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode($"Assets/_Game/Scenes/{map}.unity",
                    new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
                yield return null; yield return null;
                var player = Object.FindAnyObjectByType<PlayerHealth>();
                player.incomingMult = 0f;
                var waves = Object.FindAnyObjectByType<WaveManager>();
                waves.enabled = false; waves.StopAllCoroutines();
                foreach (var e in Object.FindObjectsByType<EnemyHealth>(FindObjectsInactive.Exclude)) Object.Destroy(e.gameObject);
                Vehicle car = null;
                foreach (var v in Object.FindObjectsByType<Vehicle>(FindObjectsInactive.Exclude)) if (v.kind == VehicleKind.Car) car = v;
                var near = car != null ? car.transform.position : player.transform.position;
                bool installed = car != null;
                if (!installed)
                {
                    car = Make("r-79.glb", near);
                    yield return null;
                }
                foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude)) c.enabled = false;
                foreach (var d in Object.FindObjectsByType<UnityEngine.UIElements.UIDocument>(FindObjectsInactive.Exclude)) d.enabled = false;
                var driver = Object.FindAnyObjectByType<VehicleDriver>();
                if (driver != null)
                {
                    driver.Enter(car);
                    yield return new WaitForSeconds(0.3f);
                    typeof(VehicleDriver).GetField("firstPerson", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(driver, true);
                    yield return null; yield return null;
                    foreach (int q in Levels) { yield return Quality(q); yield return Shot($"apres-{map}-{Name(q)}-volant", 1672, 941); }
                    typeof(VehicleDriver).GetField("firstPerson", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(driver, false);
                    yield return null; yield return null;
                    driver.enabled = false;
                }
                else car.Occupy(0f);
                if (installed)
                {
                    // vraie conduite : on roule puis on freine, et on regarde où sont les pneus
                    car.Input = new VehicleInput { forward = 0.6f };
                    yield return new WaitForSeconds(1.2f);
                    car.Input = new VehicleInput { handbrake = true };
                    yield return new WaitForSeconds(1.5f);
                    Gap(car, map + " après conduite", report);
                    yield return Quality(1);
                    player.GetComponent<PlayerViewController>().enabled = false;
                    foreach (var m in player.GetComponentsInChildren<Renderer>()) m.enabled = false;
                    foreach (var side in new[] { 1f, -1f })
                        yield return Shot($"apres-{map}-conduite{(side > 0f ? "-g" : "-d")}", 1672, 941, () => Aim(Camera.main, car.transform, Toward("", new Vector3(5.5f, side * 4.5f, 1.6f), new Vector3(0f, 0f, 0.8f), 0.9f)));
                }
                player.GetComponent<PlayerViewController>().enabled = false;
                foreach (var m in player.GetComponentsInChildren<Renderer>()) m.enabled = false;
                car.enabled = false;
                car.Body.isKinematic = true;
                Assert.IsTrue(Stage(near, car, CarViews, new Vector3(1.6f, 1.1f, 3f), out var spot, out float turn), "aucune place dégagée");
                var cam = Camera.main;
                foreach (string label in new[] { "apres", "avant" }) // « avant » : ancien modèle, posé le temps de la comparaison
                {
                    if (label == "avant")
                    {
                        if (UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(Art + "r-79-avant.glb") == null) break;
                        car.gameObject.SetActive(false);
                        car = Make("r-79-avant.glb", near);
                        yield return null;
                        foreach (var l in car.GetComponentsInChildren<Light>()) l.enabled = true;
                        car.enabled = false;
                        car.Body.isKinematic = true;
                        car.Body.interpolation = RigidbodyInterpolation.None;
                    }
                    car.transform.SetPositionAndRotation(spot, Quaternion.Euler(0f, turn, 0f));
                    car.Body.position = spot; car.Body.rotation = car.transform.rotation;
                    Physics.SyncTransforms();
                    for (int i = 0; i < 4; i++) yield return new WaitForFixedUpdate();
                    yield return null;
                    Gap(car, map + " " + label + " posée", report);
                    ShadowState(car);
                    foreach (int q in Levels)
                    {
                        yield return Quality(q);
                        foreach (var view in Light ? new[] { CarViews[0] } : CarViews)
                        {
                            Aim(cam, car.transform, view);
                            yield return null;
                            yield return Shot($"{label}-{map}-{Name(q)}-{view.name}", 1672, 941, () => Aim(cam, car.transform, view));
                        }
                        if (Light) // comparaison : même ombre, autre shader
                        {
                            var shade = car.GetComponentInChildren<ContactShadow>().GetComponent<MeshRenderer>().sharedMaterial;
                            shade.shader = Shader.Find("UI/Default"); shade.renderQueue = 3050;
                            yield return Shot($"ombre-essai-ui", 1672, 941, () => Aim(cam, car.transform, CarViews[0]));
                        }
                        Aim(cam, car.transform, CarViews[0]);
                        yield return Cost(cam, car, $"{label} {map} {Name(q)}", report);
                    }
                }
            }
            QualitySettings.renderPipeline = pipeline;
            File.WriteAllLines(Out + "cout.txt", report);
        }

        static Vehicle Make(string model, Vector3 near) => VehicleBuilder.Build(VehicleKind.Car,
            Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(Art + model)), near + Vector3.up * 30f, Quaternion.identity, VehicleBuilder.PlayArea(near));

        /// « leger.txt » : rendu PC seul, petites images, pas de mesure de coût, pour ne pas charger la machine.
        static bool Light => File.Exists(Out + "../leger.txt");
        static int[] Levels => Light ? new[] { 1 } : new[] { 1, 0 };

        static string Name(int q) => q == 0 ? "mobile" : "pc";

        static IEnumerator Quality(int level)
        {
            // le niveau « Mobile » n'existe pas sur PC : on prend directement son rendu
            QualitySettings.renderPipeline = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.RenderPipelineAsset>(
                UnityEditor.AssetDatabase.GUIDToAssetPath(level == 0 ? "5e6cbd92db86f4b18aec3ed561671858" : "4b83569d67af61e458304325a23e5dfd"));
            Assert.IsNotNull(QualitySettings.renderPipeline);
            for (int i = 0; i < 4; i++) yield return null;
        }

        static void Aim(Camera cam, Transform car, View view)
        {
            cam.transform.position = car.TransformPoint(Map(view.eye));
            cam.transform.rotation = Quaternion.LookRotation(car.TransformDirection(Map(view.dir)));
            cam.fieldOfView = 2f * Mathf.Atan(0.5f / view.focal * 941f / 1672f) * Mathf.Rad2Deg;
        }

        /// Le décor tel qu'on le voit : maillages rendus solides un instant (poteaux et bannières n'ont pas toujours de collision).
        static List<GameObject> Solid(Component car)
        {
            var solid = new List<GameObject>();
            var seen = new HashSet<Mesh>();
            foreach (var m in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude))
            {
                var shown = m.GetComponent<MeshRenderer>();
                if (m.sharedMesh == null || shown == null || !shown.enabled || m.transform.IsChildOf(car.transform)) continue;
                bool merged = shown.isPartOfStaticBatch;
                if (merged && !seen.Add(m.sharedMesh)) continue;
                var copy = new GameObject("Essai");
                if (!merged) { copy.transform.SetPositionAndRotation(m.transform.position, m.transform.rotation); copy.transform.localScale = m.transform.lossyScale; }
                copy.AddComponent<MeshCollider>().sharedMesh = m.sharedMesh;
                solid.Add(copy);
            }
            return solid;
        }

        /// Écart entre le bas de chaque pneu, le sol des collisions et le sol visible.
        static void Gap(Vehicle car, string name, List<string> report)
        {
            foreach (var c in car.GetComponentsInChildren<Collider>()) c.enabled = false;
            Physics.SyncTransforms();
            string line = name + " :";
            var tyres = new List<Bounds>();
            foreach (var r in car.GetComponentsInChildren<MeshRenderer>()) if (r.name.StartsWith("Wheel_") || r.transform.parent.name.StartsWith("Wheel_")) tyres.Add(r.bounds);
            var ground = new List<float>();
            foreach (var t in tyres) ground.Add(Physics.Raycast(new Vector3(t.center.x, t.center.y, t.center.z), Vector3.down, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore) ? hit.point.y : float.NaN);
            var solid = Solid(car);
            Physics.SyncTransforms();
            for (int i = 0; i < tyres.Count; i++)
            {
                float seen = Physics.Raycast(tyres[i].center, Vector3.down, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore) ? hit.point.y : float.NaN;
                line += $" [bas {tyres[i].min.y * 100f:F1} cm, collision {ground[i] * 100f:F1}, visible {seen * 100f:F1} ]";
            }
            foreach (var g in solid) Object.DestroyImmediate(g);
            foreach (var c in car.GetComponentsInChildren<Collider>()) c.enabled = true;
            report.Add(line); Debug.Log("SOL " + line);
        }

        /// Sol plat où aucune des vues n'est bouchée.
        static bool Stage(Vector3 near, Component car, View[] views, Vector3 room, out Vector3 place, out float turn)
        {
            place = default; turn = 0f;
            foreach (var c in car.GetComponentsInChildren<Collider>()) c.enabled = false;
            Physics.SyncTransforms();
            float best = float.MaxValue;
            var solid = Solid(car);
            Physics.SyncTransforms();
            for (float x = -60f; x <= 60f; x += 3f)
            for (float z = -60f; z <= 60f; z += 3f)
            {
                if (!NavMesh.SamplePosition(new Vector3(near.x + x, near.y, near.z + z), out var hit, 0.6f, NavMesh.AllAreas)) continue;
                if (!Physics.Raycast(hit.position + Vector3.up, Vector3.down, out var ground, 2f)) continue;
                for (int a = 0; a < 360; a += 30)
                {
                    var way = Quaternion.Euler(0f, a, 0f);
                    if (Physics.CheckBox(ground.point + Vector3.up * (room.y + 0.4f), room, way, ~0, QueryTriggerInteraction.Ignore)) continue;
                    float score = new Vector2(x, z).magnitude * 0.02f;
                    foreach (var view in views)
                    {
                        var eye = ground.point + way * Map(view.eye);
                        if (Physics.CheckSphere(eye, 0.3f, ~0, QueryTriggerInteraction.Ignore)) score += 3f;
                        foreach (var p in new[] { new Vector3(2.4f, 0.9f, 1f), new Vector3(2.4f, -0.9f, 1f), new Vector3(-2.4f, 0.9f, 1f), new Vector3(-2.4f, -0.9f, 1f), new Vector3(0f, 0f, 2f) })
                        {
                            var to = ground.point + way * Map(p) - eye;
                            if (Physics.Raycast(eye, to, to.magnitude * 0.97f, ~0, QueryTriggerInteraction.Ignore)) score += 1f;
                        }
                    }
                    if (score >= best) continue;
                    best = score; place = ground.point; turn = a;
                }
            }
            foreach (var c in solid) Object.DestroyImmediate(c);
            foreach (var c in car.GetComponentsInChildren<Collider>()) c.enabled = true;
            Debug.Log($"place retenue : {place}, {turn}°, gêne {best:F1}");
            return best < float.MaxValue;
        }

        /// Coût de la voiture seule : images avec et sans elle, en alternance, pour que la charge du PC pèse pareil des deux côtés.
        static IEnumerator Cost(Camera cam, Component car, string name, List<string> report)
        {
            if (Light) yield break;
            var parts = car.GetComponentsInChildren<Renderer>();
            var lights = car.GetComponentsInChildren<Light>();
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.DefaultHDR);
            var pixel = new Texture2D(1, 1, TextureFormat.RGBAHalf, false);
            var watch = new System.Diagnostics.Stopwatch();
            var with = new List<double>(); var without = new List<double>();
            cam.targetTexture = rt;
            for (int i = 0; i < 160; i++)
            {
                bool shown = i % 2 == 0;
                foreach (var r in parts) r.enabled = shown;
                foreach (var l in lights) l.enabled = shown;
                watch.Restart();
                for (int k = 0; k < 4; k++) cam.Render();
                RenderTexture.active = rt; pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null; // attend la carte graphique
                watch.Stop();
                if (i >= 20) (shown ? with : without).Add(watch.Elapsed.TotalMilliseconds / 4.0);
                if (i % 8 == 7) yield return null;
            }
            cam.targetTexture = null;
            foreach (var r in parts) r.enabled = true;
            foreach (var l in lights) l.enabled = true;
            Object.Destroy(rt); Object.Destroy(pixel);
            with.Sort(); without.Sort();
            double a = with[with.Count / 2], b = without[without.Count / 2];
            string line = $"{name} : avec {a:F2} ms, sans {b:F2} ms, voiture {a - b:F2} ms";
            report.Add(line); Debug.Log("COUT " + line);
        }

        static IEnumerator Shot(string name, int width, int height, System.Action aim = null)
        {
            if (Light) { width = width * 6 / 10; height = height * 6 / 10; }
            float speed = Time.timeScale;
            Time.timeScale = 0.0001f;
            var cam = Camera.main;
            // image flottante, comme à l'écran : une image 8 bits couperait le halo des lumières
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.DefaultHDR);
            var flat = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt;
            yield return null;
            aim?.Invoke();
            cam.Render();
            Graphics.Blit(rt, flat);
            RenderTexture.active = flat;
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, width, height), 0, 0); picture.Apply();
            RenderTexture.active = null; cam.targetTexture = null;
            File.WriteAllBytes($"{Out}{name}.jpg", picture.EncodeToJPG(92));
            Object.Destroy(rt); Object.Destroy(flat); Object.Destroy(picture);
            Time.timeScale = speed;
        }
    }
}
#endif
