#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Data.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Game.Runtime.PlayTests
{
    /// À lancer à la main : boutons des séries sur téléphone, visée et explosion de la frappe, mine → tools/work/cap/serie-*.png
    [Explicit]
    public class StreakCaptures
    {
        const string Out = "tools/work/cap";

        [UnityTest, Timeout(600000)]
        public IEnumerator Phone()
        {
            LogAssert.ignoreFailingMessages = true;
            Time.timeScale = 1f;
            Assert.IsNotNull(MetaProgress.PathOverride, "jamais la vraie sauvegarde");
            var save = new SaveData { selectedLoadout = new List<string> { "airstrike", "mine", "raptor" } };
            save.settings.defaultView = "third";
            foreach (var key in new[] { "frag", "smoke", "medkit" }) save.consumables[key] = 2;
            File.WriteAllText(MetaProgress.PathOverride, SaveMigration.ToJson(save));
            var screen = InputSystem.AddDevice<Touchscreen>();
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Urban.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null;
            var motor = Object.FindAnyObjectByType<PlayerMotor>();
            motor.GetComponent<PlayerHealth>().incomingMult = 0f;
            Object.FindAnyObjectByType<WeaponController>().enabled = false;
            var waves = Object.FindAnyObjectByType<WaveManager>();
            waves.enabled = false; waves.StopAllCoroutines();
            foreach (var e in Object.FindObjectsByType<EnemyHealth>(FindObjectsInactive.Exclude)) Object.Destroy(e.gameObject);
            var alive = (List<EnemyHealth>)typeof(WaveManager).GetField("alive", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(waves);
            alive.Clear();
            yield return new WaitForSeconds(1f);
            Face(motor);
            yield return new WaitForSeconds(0.5f);
            Group(motor, waves, alive, 13f);
            yield return new WaitForSeconds(0.5f);
            yield return Shot("serie-0-pas-prete", 2400);
            var model = motor.GetComponent<LoadoutController>().Model;
            for (int i = 0; i < 18; i++) model.OnKill();
            yield return new WaitForSeconds(1.2f); // après l'éclat « prêt »
            yield return Shot("serie-1-16-9", 1920);
            yield return Shot("serie-2-20-9", 2400);

            var button = GameObject.Find("Button_serie-airstrike");
            var finger = new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, button.transform.position) };
            var look = motor.GetComponent<PlayerLook>();
            look.AddLook(new Vector2(0f, -70f)); // vers le sol, devant le groupe
            yield return null; yield return null;
            ExecuteEvents.Execute(button, finger, ExecuteEvents.pointerDownHandler);
            yield return null; yield return null;
            yield return Shot("serie-3-frappe-visee", 2400);
            finger.position = RectTransformUtility.WorldToScreenPoint(null, button.transform.position);
            ExecuteEvents.Execute(button, finger, ExecuteEvents.pointerUpHandler);
            yield return new WaitForSeconds(1.15f);
            yield return Shot("serie-4-frappe", 2400);
            yield return new WaitForSeconds(3f);

            foreach (var e in Object.FindObjectsByType<EnemyHealth>(FindObjectsInactive.Exclude)) Object.Destroy(e.gameObject);
            alive.Clear();
            var props = GameContext.Instance.database.placeholders;
            var at = motor.transform.position + motor.transform.forward * 7f;
            if (UnityEngine.AI.NavMesh.SamplePosition(at, out var ground, 3f, UnityEngine.AI.NavMesh.AllAreas)) at = ground.position;
            ProximityMine.Place(at, waves, props.mineModel);
            Group(motor, waves, alive, 10.5f);
            yield return new WaitForSeconds(1.3f);
            yield return Shot("serie-5-mine-posee", 2400);
            foreach (var e in alive) if (e != null) e.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(Vector3.MoveTowards(e.transform.position, at, Mathf.Max(0f, Vector3.Distance(e.transform.position, at) - 1.7f)));
            yield return new WaitForSeconds(0.14f);
            yield return Shot("serie-6-mine", 2400);
            InputSystem.RemoveDevice(screen);
        }

        /// Les quatre états, PC et téléphone, sur la carte claire et la carte sombre ; puis les images d'une jauge qui se termine.
        [UnityTest, Timeout(900000)]
        public IEnumerator States()
        {
            LogAssert.ignoreFailingMessages = true;
            foreach (string map in new[] { "Urban", "Orion" })
                foreach (bool phone in new[] { false, true })
                {
                    Time.timeScale = 1f;
                    var save = new SaveData { selectedLoadout = new List<string> { "raptor", "airstrike", "exosuit" } };
                    save.settings.defaultView = "third";
                    save.consumables["frag"] = 2;
                    File.WriteAllText(MetaProgress.PathOverride, SaveMigration.ToJson(save));
                    var screen = phone ? InputSystem.AddDevice<Touchscreen>() : null;
                    yield return TouchScreenStates.Open(map);
                    foreach (var e in Object.FindObjectsByType<EnemyHealth>(FindObjectsInactive.Exclude)) Object.Destroy(e.gameObject);
                    var loadout = Object.FindAnyObjectByType<LoadoutController>();
                    loadout.GetComponent<PlayerHealth>().incomingMult = 0f;
                    Face(loadout.GetComponent<PlayerMotor>());
                    yield return new WaitForSeconds(1.5f);
                    string prefix = $"serie-etat-{map}-{(phone ? "tel" : "pc")}-";
                    int width = phone ? 2400 : 1920;
                    var model = loadout.Model;
                    yield return Shot(prefix + "1-vide", width);
                    for (int i = 0; i < 8; i++) model.OnKill();
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(prefix + "2-moitie", width);
                    if (map == "Urban") yield return Film(phone ? "tel" : "pc", model);
                    model.FillAll();
                    yield return new WaitForSeconds(1.7f);
                    yield return Shot(prefix + "3-pret", width);
                    foreach (var k in model.Selected) { model.Lock(k); model.Reset(k); }
                    for (int i = 0; i < 5; i++) model.OnKill();
                    yield return new WaitForSeconds(0.5f);
                    yield return Shot(prefix + "4-vague-suivante", width);
                    if (screen != null) InputSystem.RemoveDevice(screen);
                }
        }

        /// 5 s à 30 images/s : une élimination toutes les 0,3 s jusqu'à « prêt », puis la respiration.
        static IEnumerator Film(string name, LoadoutModel model)
        {
            string folder = Path.Combine(Path.GetTempPath(), "serie-film-" + name); // images de travail, hors du projet
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Directory.CreateDirectory(folder);
            var cam = Camera.main; var rt = new RenderTexture(1920, 1080, 24) { antiAliasing = 4 }; cam.targetTexture = rt;
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude).Where(c => c.isRootCanvas).ToList();
            foreach (var c in canvases) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = cam.nearClipPlane + 0.01f; }
            Time.captureDeltaTime = 1f / 30f;
            yield return null; yield return null;
            foreach (var t in Object.FindObjectsByType<Text>(FindObjectsInactive.Exclude)) t.SetAllDirty();
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            for (int f = 0; f < 150; f++)
            {
                if (f % 9 == 4 && model.Fill("airstrike") < 1f) model.OnKill();
                yield return null;
                Canvas.ForceUpdateCanvases(); cam.Render();
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); tex.Apply(); RenderTexture.active = null;
                File.WriteAllBytes($"{folder}/{f:0000}.jpg", tex.EncodeToJPG(92));
            }
            Time.captureDeltaTime = 0f;
            cam.targetTexture = null;
            foreach (var c in canvases) if (c != null) c.renderMode = RenderMode.ScreenSpaceOverlay;
            Object.Destroy(rt); Object.Destroy(tex);
            Debug.Log("FILM " + folder);
        }

        /// Tourne le joueur vers la rue la plus dégagée.
        static void Face(PlayerMotor motor)
        {
            float best = 0f; var from = motor.transform.position + Vector3.up;
            Quaternion heading = motor.transform.rotation;
            for (int a = 0; a < 36; a++)
            {
                var turn = Quaternion.Euler(0f, a * 10f, 0f);
                float free = Physics.SphereCast(from + turn * Vector3.forward, 0.6f, turn * Vector3.forward, out var hit, 40f) ? hit.distance : 40f;
                if (free > best) { best = free; heading = turn; }
            }
            motor.transform.rotation = heading;
        }

        static void Group(PlayerMotor motor, WaveManager waves, List<EnemyHealth> alive, float distance)
        {
            var spawner = Object.FindAnyObjectByType<EnemySpawner>();
            var data = GameContext.Instance.database.enemies.First(e => e != null && e.id == "shooter");
            foreach (float x in new[] { -2.4f, 0f, 2.4f })
            {
                var enemy = spawner.Spawn(data, motor.transform.position + motor.transform.forward * (distance + Mathf.Abs(x) * 0.3f) + motor.transform.right * x, 5);
                if (enemy == null) continue;
                enemy.transform.rotation = Quaternion.LookRotation(-motor.transform.forward);
                enemy.GetComponent<EnemyController>().Suppress(9999f);
                alive.Add(enemy);
            }
        }

        static IEnumerator Shot(string name, int width)
        {
            float speed = Time.timeScale;
            Time.timeScale = 0.0001f;
            var cam = Camera.main;
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude);
            var rt = new RenderTexture(width, 1080, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;
            foreach (var c in canvases) if (c.isRootCanvas) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = cam.nearClipPlane + 0.01f; }
            yield return null;
            foreach (var t in Object.FindObjectsByType<Text>(FindObjectsInactive.Exclude)) t.SetAllDirty();
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(width, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, 1080), 0, 0); tex.Apply();
            RenderTexture.active = null; cam.targetTexture = null;
            foreach (var c in canvases) if (c != null && c.isRootCanvas) c.renderMode = RenderMode.ScreenSpaceOverlay;
            Time.timeScale = speed;
            Directory.CreateDirectory(Out);
            File.WriteAllBytes($"{Out}/{name}.png", tex.EncodeToPNG());
            Object.Destroy(rt); Object.Destroy(tex);
        }
    }
}
#endif
