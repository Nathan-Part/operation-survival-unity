#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Reflection;
using Game.Data;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    /// Attend la fin des LateUpdate (WaitForEndOfFrame ne revient jamais en mode batch) : pose, mains et caméra sont à jour.
    public static class Late
    {
        [DefaultExecutionOrder(1000)] class Runner : MonoBehaviour
        {
            public System.Action Act;
            void LateUpdate() { var act = Act; Act = null; act?.Invoke(); }
        }
        static Runner runner;
        public static void Do(System.Action act)
        {
            if (runner == null) runner = new GameObject("Late").AddComponent<Runner>();
            runner.Act += act;
        }
    }

    /// À lancer à la main : choc de la voiture filmé à pas fixe, 30 images/s, 1280 × 720. Images dans tools/work/animations/film/<version>-<scène>[-ralenti]/
    [Explicit]
    public class ImpactFilm
    {
        const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        AnimationLibrary library;
        MotionLibrary motions;
        float physics;

        [SetUp] public void Begin() => physics = Time.fixedDeltaTime;
        [TearDown] public void End()
        {
            Time.captureDeltaTime = 0f; Time.timeScale = 1f; Time.fixedDeltaTime = physics;
            if (library != null && motions != null) library.motions = motions;
        }

        /// Le jeu sans aucun des mouvements en plus.
        [UnityTest, Timeout(1200000)] public IEnumerator Before() => Film("actuel", false);
        [UnityTest, Timeout(1200000)] public IEnumerator After() => Film("nouveau", true);

        /// Lignes de 26 m vides de sol plat, dont tout le trajet du corps se voit depuis la caméra de côté. Les mieux éclairées d'abord.
        static System.Collections.Generic.List<(Vector3 start, Vector3 ahead, Vector3 side)> Lanes(Vector3 near, Transform car)
        {
            var sun = Vector3.forward;
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude)) if (l.type == LightType.Directional) sun = l.transform.forward;
            var found = new System.Collections.Generic.List<(float score, Vector3 start, Vector3 ahead, Vector3 side)>();
            int straight = 0;
            bool Blocked(Vector3 a, Vector3 b) => Physics.Linecast(a, b, ~0, QueryTriggerInteraction.Ignore) || Physics.Linecast(b, a, ~0, QueryTriggerInteraction.Ignore);
            for (float x = -100f; x <= 100f; x += 3f)
            for (float z = -100f; z <= 100f; z += 3f)
            {
                if (!UnityEngine.AI.NavMesh.SamplePosition(new Vector3(near.x + x, near.y, near.z + z), out var spot, 0.5f, UnityEngine.AI.NavMesh.AllAreas) || Mathf.Abs(spot.position.y - near.y) > 1.5f) continue;
                for (int a = 0; a < 360; a += 45)
                {
                    var way = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                    if (Physics.BoxCast(spot.position + Vector3.up * 1.5f - way * 3f, new Vector3(1.6f, 1.2f, 0.2f), way, Quaternion.LookRotation(way), 27f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (!Physics.Raycast(spot.position + way * 8f + Vector3.up, Vector3.down, 1.4f) || !Physics.Raycast(spot.position + way * 22f + Vector3.up, Vector3.down, 1.4f)) continue;
                    if (Physics.CheckBox(spot.position + Vector3.up * 1.6f, new Vector3(1.6f, 1.1f, 3.2f), Quaternion.LookRotation(way), ~0, QueryTriggerInteraction.Ignore)) continue;
                    straight++;
                    foreach (int s in new[] { -1, 1 })
                    {
                        var right = Quaternion.Euler(0f, 90f * s, 0f) * way;
                        bool clear = true;
                        for (float d = 6f; d <= 21f && clear; d += 1f)
                        {
                            var body = spot.position + way * d; var eye = body + right * 4f + way * 0.5f + Vector3.up * 1.5f;
                            clear = !Physics.CheckSphere(eye, 0.4f, ~0, QueryTriggerInteraction.Ignore);
                            for (float w = -2.5f; w <= 2.5f && clear; w += 1.25f)
                                clear = !Blocked(eye, body + way * w + Vector3.up * 0.3f) && !Blocked(eye, body + way * w + Vector3.up * 1.6f);
                        }
                        if (clear) found.Add((Vector3.Dot(-right, sun) * 4f - (spot.position - near).magnitude * 0.02f, spot.position, way, right));
                    }
                }
            }
            Debug.Log($"[film] lignes droites {straight}, visibles {found.Count}");
            found.Sort((p, q) => q.score.CompareTo(p.score));
            var kept = new System.Collections.Generic.List<(Vector3 start, Vector3 ahead, Vector3 side)>();
            foreach (var f in found) // emplacements différents
                if (!kept.Exists(k => (k.start - f.start).magnitude < 7f && Vector3.Dot(k.side, f.side) > 0.5f)) kept.Add((f.start, f.ahead, f.side));
            return kept;
        }

        /// Aperçu des emplacements → tools/work/animations/film/lignes/
        [UnityTest, Timeout(600000)]
        public IEnumerator Places()
        {
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Orion.unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude)) c.enabled = false;
            Vehicle car = null;
            foreach (var v in Object.FindObjectsByType<Vehicle>(FindObjectsInactive.Exclude)) if (v.kind == VehicleKind.Car) car = v;
            var lanes = Lanes(car.transform.position, car.transform);
            Debug.Log($"[film] {lanes.Count} emplacements");
            const string folder = "tools/work/animations/film/lignes";
            Directory.CreateDirectory(folder);
            foreach (var old in Directory.GetFiles(folder, "*.jpg")) File.Delete(old);
            var cam = Camera.main; var rt = new RenderTexture(640, 360, 24); var tex = new Texture2D(640, 360, TextureFormat.RGB24, false);
            for (int i = 0; i < Mathf.Min(12, lanes.Count); i++)
                foreach (float d in new[] { 6f, 11f, 16f, 21f })
                {
                    var (start, ahead, side) = lanes[i]; string file = $"{folder}/{i:00}-{d:00}.jpg";
                    Late.Do(() =>
                    {
                        var at = start + ahead * d;
                        cam.transform.position = at + side * 4f + ahead * 0.5f + Vector3.up * 1.5f; cam.transform.LookAt(at + Vector3.up * 0.8f);
                        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 640, 360), 0, 0);
                        RenderTexture.active = null; cam.targetTexture = null; File.WriteAllBytes(file, tex.EncodeToJPG(85));
                    });
                    yield return null; yield return null;
                }
        }

        IEnumerator Film(string version, bool extra)
        {
            foreach (var (name, id, hp, speed, seconds) in new[] { ("tue", null, 1, 15f, 4.5f), ("vivant", null, 5000, 11.1f, 6f), ("lourd", "tank", 50000, 13.9f, 4f) })
                foreach (bool slow in new[] { false, true })
                {
                    Time.captureDeltaTime = 0f; Time.timeScale = 1f; Time.fixedDeltaTime = physics;
                    UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Orion.unity",
                        new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
                    yield return null; yield return null;
                    var spawner = Object.FindAnyObjectByType<EnemySpawner>();
                    library = GameContext.Instance.database.animationLibrary;
                    if (motions == null) motions = library.motions;
                    library.motions = extra ? motions : null;
                    var driver = Object.FindAnyObjectByType<VehicleDriver>();
                    driver.GetComponent<PlayerHealth>().incomingMult = 0f;
                    var waves = Object.FindAnyObjectByType<WaveManager>();
                    waves.enabled = false; waves.StopAllCoroutines();
                    foreach (var e in Object.FindObjectsByType<EnemyHealth>(FindObjectsInactive.Exclude)) Object.Destroy(e.gameObject);
                    Vehicle car = null;
                    foreach (var v in Object.FindObjectsByType<Vehicle>(FindObjectsInactive.Exclude)) if (v.kind == VehicleKind.Car) car = v;
                    var lanes = Lanes(car.transform.position, car.transform);
                    driver.Enter(car);
                    yield return new WaitForSeconds(0.3f);
                    yield return null;
                    driver.enabled = false;
                    Assert.Greater(lanes.Count, 0, "aucune ligne droite dégagée");
                    int pick = int.TryParse(System.Environment.GetEnvironmentVariable("FILM_LIGNE"), out int wanted) ? wanted : 0;
                    var (start, ahead, side) = lanes[Mathf.Min(pick, lanes.Count - 1)];
                    var turned = Quaternion.LookRotation(ahead);
                    typeof(Vehicle).GetField("yaw", Hidden).SetValue(car, turned.eulerAngles.y);
                    car.transform.SetPositionAndRotation(start, turned); car.Body.position = start; car.Body.rotation = turned;
                    Debug.Log($"[film] départ {start}, sens {ahead}");
                    Time.captureDeltaTime = 1f / 30f;
                    yield return new WaitForSeconds(0.3f);
                    Assert.IsTrue(UnityEngine.AI.NavMesh.SamplePosition(car.transform.position + ahead * 8f, out var spot, 3f, UnityEngine.AI.NavMesh.AllAreas));
                    var data = System.Array.Find(GameContext.Instance.database.enemies, e => e != null && (id != null ? e.id == id : !e.melee && e.scale == 1f && e.id != "shielder"));
                    var enemy = spawner.Spawn(data, spot.position, 1);
                    typeof(EnemyHealth).GetProperty("Health").SetValue(enemy, hp);
                    enemy.GetComponent<EnemyController>().Suppress(4f);
                    enemy.transform.rotation = Quaternion.LookRotation(-ahead);
                    foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude)) c.enabled = false;
                    yield return new WaitForSeconds(0.4f);

                    string folder = $"tools/work/animations/film/{version}-{name}{(slow ? "-ralenti" : "")}";
                    Directory.CreateDirectory(folder);
                    foreach (var old in Directory.GetFiles(folder, "*.jpg")) File.Delete(old);
                    var cam = Camera.main;
                    var rt = new RenderTexture(1280, 720, 24) { antiAliasing = 4 };
                    var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                    Transform hips = null;
                    foreach (var t in enemy.GetComponentsInChildren<Transform>()) if (t.name == "Hips") hips = t;
                    var follow = enemy.transform.position;
                    int frame = 0;
                    void Take()
                    {
                        var body = hips.position; body.y = enemy.transform.position.y;
                        follow = Vector3.Lerp(follow, body, slow ? 0.2f : 0.45f);
                        cam.transform.position = follow + side * 4f + ahead * 0.5f + Vector3.up * 1.5f;
                        cam.transform.LookAt(follow + Vector3.up * 0.8f);
                        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
                        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                        RenderTexture.active = null; cam.targetTexture = null;
                        File.WriteAllBytes($"{folder}/{frame++:0000}.jpg", tex.EncodeToJPG(95));
                    }

                                        if (!slow) for (int i = 0; i < 12; i++) { Late.Do(Take); yield return null; }
                    typeof(CarModel).GetProperty("Speed").SetValue(car.Car, speed);
                    car.Body.linearVelocity = ahead * speed;
                    car.Input = new VehicleInput { forward = 1f };
                    float begin = Time.time;
                    EnemyThrow thrown = null;
                    float hit = -1f;
                    while (Time.time - begin < seconds)
                    {
                        yield return null;
                        if (thrown == null && (thrown = enemy.GetComponent<EnemyThrow>()) != null) { hit = Time.time; car.Input = new VehicleInput { handbrake = true }; }
                        float gap = Vector3.Dot(enemy.transform.position - car.transform.position, ahead);
                        if (slow)
                        {
                            if (Time.timeScale == 1f && gap < 4.6f) { Time.timeScale = 0.25f; Time.fixedDeltaTime = physics * 0.25f; }
                            if (Time.timeScale == 1f) continue;
                            if (hit >= 0f && Time.time - hit > (id == "tank" ? 0.7f : 1.25f)) break;
                        }
                        Late.Do(Take);
                    }
                    yield return null;
                    Assert.IsNotNull(thrown, "pas de choc");
                    Debug.Log($"[film] {folder} : {frame} images, choc à {hit - begin:0.00} s");
                    Object.Destroy(rt); Object.Destroy(tex);
                }
        }
    }
}
#endif
