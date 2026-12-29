#if UNITY_EDITOR
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Runtime.PlayTests
{
    /// Photos au volant et en vol sur Orion, HUD compris (à lancer à la main, jamais dans la suite) :
    /// bash tools/unity.sh test PlayMode Game.Runtime.PlayTests.VehicleCaptures → tools/work/cap/vehicule-*.jpg
    [Explicit]
    public class VehicleCaptures
    {
        const string Trial = "Assets/_Game/Scenes/Orion_EssaiVehicules.unity"; // copie d'essai (VehicleInstaller.InstallTrial)

        /// Panneau « Série de points » et ses 7 cartes, en 16:9 et au format téléphone.
        [UnityTest, Timeout(60000)]
        public IEnumerator Panel()
        {
            Assert.IsNotNull(MetaProgress.PathOverride, "jamais la vraie sauvegarde");
            Time.timeScale = 1f;
            Directory.CreateDirectory("tools/work/cap");
            var save = new Game.Data.Save.SaveData();
            save.selectedLoadout[0] = "exosuit";
            File.WriteAllText(MetaProgress.PathOverride, Game.Data.Save.SaveMigration.ToJson(save));
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Home.unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            File.Delete(MetaProgress.PathOverride);
            var document = Object.FindAnyObjectByType<LoadoutPanelController>().GetComponent<UIDocument>();
            document.rootVisualElement.Q("loadout-panel").RemoveFromClassList("hidden");
            foreach (var (w, h, name) in new[] { (1600, 900, "32-panneau"), (2340, 1080, "33-panneau-telephone") })
            {
                var target = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                document.panelSettings.targetTexture = target;
                for (int i = 0; i < 10; i++) yield return null;
                RenderTexture.active = target;
                var picture = new Texture2D(w, h, TextureFormat.RGB24, false);
                picture.ReadPixels(new Rect(0, 0, w, h), 0, 0); picture.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes($"tools/work/cap/vehicule-{name}.jpg", picture.EncodeToJPG(90));
                document.panelSettings.targetTexture = null;
                Object.Destroy(picture); Object.Destroy(target);
            }
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Orion()
        {
            Time.timeScale = 1f;
            Directory.CreateDirectory("tools/work/cap");
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(File.Exists(Trial) ? Trial : "Assets/_Game/Scenes/Orion.unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            var driver = Object.FindAnyObjectByType<VehicleDriver>();
            Assert.IsNotNull(driver, "aucun véhicule sur Orion (VehicleInstaller)");
            var health = driver.GetComponent<PlayerHealth>();
            health.incomingMult = 0f; // photos seulement
            Vehicle car = null, heli = null;
            foreach (var v in Object.FindObjectsByType<Vehicle>(FindObjectsInactive.Exclude)) if (v.kind == VehicleKind.Car) car = v; else heli = v;

            var body = driver.GetComponent<CharacterController>();
            body.enabled = false;
            driver.transform.position = car.ExitLeft.position + Vector3.up * 0.1f;
            driver.transform.LookAt(new Vector3(car.transform.position.x, driver.transform.position.y, car.transform.position.z));
            body.enabled = true;
            yield return new WaitForSeconds(0.5f);
            yield return Shot("0-invite");

            driver.Enter(car);
            yield return new WaitForSeconds(0.3f);
            yield return Shot("1-voiture-depart");
            driver.enabled = false; // plus de clavier : le test tient les commandes
            car.Input = new VehicleInput { forward = 1f };
            yield return new WaitForSeconds(1.1f);
            driver.enabled = true;
            yield return null;
            yield return Shot("2-voiture-roule");
            yield return FirstPerson(driver, car, "3-volant");
            car.Input = new VehicleInput { handbrake = true };
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(driver.TryLeave(), "sortie de la voiture");
            yield return new WaitForSeconds(0.4f);
            yield return Shot("4-sorti");

            driver.Enter(heli);
            yield return new WaitForSeconds(0.3f);
            yield return Shot("5-helico-pose");
            driver.enabled = false;
            heli.Input = new VehicleInput { lift = 1f };
            yield return new WaitForSeconds(5f);
            heli.Input = new VehicleInput { forward = 0.7f, turn = 0.15f };
            yield return new WaitForSeconds(1.5f);
            driver.enabled = true;
            yield return new WaitForSeconds(0.9f); // la caméra redescend derrière
            yield return Shot("6-helico-vol");
            yield return FirstPerson(driver, heli, "7-helico-cockpit");
            heli.Weapons.RocketsPressed = true;
            for (int i = 0; i < 3; i++) { heli.Weapons.GunHeld = true; heli.Weapons.SendMessage("Update"); yield return null; }
            yield return Shot("8-helico-tir");

            driver.enabled = false;
            heli.Weapons.Cease();
            heli.Input = default;
            heli.Wreck.TakeDamage(heli.Wreck.Model.Max * 0.8f);
            yield return new WaitForSeconds(1.5f);
            driver.enabled = true;
            yield return null;
            yield return Shot("9-helico-feu");
            float limit = Time.time + 20f;
            while (!heli.Wreck.Exploded && Time.time < limit) yield return null;
            Assert.IsTrue(heli.Wreck.Exploded);
            yield return new WaitForSeconds(0.1f);
            yield return Shot("10b-helico-explosion-a-bord"); // ce que voit le joueur resté à bord : voiles compris
            driver.enabled = false;
            driver.GetComponent<PlayerViewController>().enabled = false;
            Look(heli.transform.position, new Vector3(11f, 0f, 9f)); // vue de l'extérieur
            yield return new WaitForSeconds(0.2f);
            yield return Shot("10-helico-explosion");
        }

        /// Explosions vues de l'extérieur : voiture, baril, grenade (même effet partout).
        [UnityTest, Timeout(300000)]
        public IEnumerator Explosions()
        {
            Time.timeScale = 1f;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(File.Exists(Trial) ? Trial : "Assets/_Game/Scenes/Orion.unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            var motor = Object.FindAnyObjectByType<PlayerMotor>();
            motor.GetComponent<PlayerHealth>().incomingMult = 0f;
            motor.GetComponent<PlayerViewController>().enabled = false;
            Vehicle car = null;
            foreach (var v in Object.FindObjectsByType<Vehicle>(FindObjectsInactive.Exclude)) if (v.kind == VehicleKind.Car) car = v;
            var at = car.transform.position;
            Look(at, car.transform.right * 8f + car.transform.forward * 5f);
            car.Wreck.Explode();
            yield return new WaitForSeconds(0.2f);
            yield return Shot("11-voiture-explosion");
            yield return new WaitForSeconds(2f);
            yield return Shot("12-voiture-carcasse");

            var barrel = Object.FindAnyObjectByType<ExplosiveBarrel>();
            for (float end = Time.time + 15f; barrel == null && Time.time < end; barrel = Object.FindAnyObjectByType<ExplosiveBarrel>()) yield return null; // posés à la vague 1
            if (barrel != null)
            {
                at = barrel.transform.position;
                Look(at, new Vector3(5f, 0f, 5f));
                barrel.Explode();
                yield return new WaitForSeconds(0.06f);
                yield return Shot("13a-baril-eclair");
                yield return new WaitForSeconds(0.15f);
                yield return Shot("13-baril-explosion");
                yield return new WaitForSeconds(0.5f);
                yield return Shot("13b-baril-fumee");
            }

            var thrower = Object.FindAnyObjectByType<ConsumableThrower>();
            const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var table = (System.Collections.IDictionary)typeof(ConsumableThrower).GetField("byKey", Hidden).GetValue(thrower);
            at = motor.transform.position + motor.transform.forward * 5f;
            Look(at, -motor.transform.forward * 8f);
            typeof(ConsumableThrower).GetMethod("Detonate", Hidden).Invoke(thrower, new[] { "frag", table["frag"], at });
            yield return new WaitForSeconds(0.2f);
            yield return Shot("14-grenade-explosion");
        }

        static void Look(Vector3 at, Vector3 offset)
        {
            var camera = Camera.main.transform;
            camera.position = at + offset + Vector3.up * 2.2f;
            camera.LookAt(at + Vector3.up);
        }

        /// Format téléphone (19,5:9) avec les boutons tactiles.
        [UnityTest, Timeout(300000)]
        public IEnumerator Phone()
        {
            Time.timeScale = 1f;
            var screen = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Touchscreen>();
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(File.Exists(Trial) ? Trial : "Assets/_Game/Scenes/Orion.unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            var driver = Object.FindAnyObjectByType<VehicleDriver>();
            driver.GetComponent<PlayerHealth>().incomingMult = 0f;
            Vehicle car = null, heli = null;
            foreach (var v in Object.FindObjectsByType<Vehicle>(FindObjectsInactive.Exclude)) if (v.kind == VehicleKind.Car) car = v; else heli = v;
            driver.Enter(car);
            yield return new WaitForSeconds(0.3f);
            yield return Shot("30-telephone-voiture", 2340);
            Assert.IsTrue(driver.TryLeave());
            yield return new WaitForSeconds(0.3f);
            driver.Enter(heli);
            yield return new WaitForSeconds(0.3f);
            yield return Shot("31-telephone-helico", 2340);
            UnityEngine.InputSystem.InputSystem.RemoveDevice(screen);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Robot()
        {
            Time.timeScale = 1f;
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(File.Exists(Trial) ? Trial : "Assets/_Game/Scenes/Orion.unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            var motor = Object.FindAnyObjectByType<PlayerMotor>();
            var health = motor.GetComponent<PlayerHealth>();
            var weapon = Object.FindAnyObjectByType<WeaponController>();
            var mount = PlayerMount.For(motor, motor.GetComponent<PlayerLook>(), health, weapon, motor.GetComponent<PlayerViewController>(),
                motor.GetComponent<PlayerDance>(), motor.GetComponentInChildren<PlayerAvatar>());
            var pilot = motor.GetComponent<ExosuitPilot>();
            if (pilot == null)
                pilot = ExosuitPilot.Install(motor, health, weapon, mount, Object.FindAnyObjectByType<WaveManager>(), Object.FindAnyObjectByType<HudController>(),
                    UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Vehicles/exosuit-mk2.glb"));
            health.incomingMult = 0f;
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(pilot.TryCall(), "pas de place pour le robot au départ d'Orion");
            motor.transform.LookAt(new Vector3(pilot.Suit.transform.position.x, motor.transform.position.y, pilot.Suit.transform.position.z));
            yield return new WaitForSeconds(0.9f);
            yield return Shot("20-robot-arrivee");
            yield return new WaitForSeconds(1.2f);
            yield return Shot("21-robot-pose");
            pilot.Board();
            Assert.IsTrue(pilot.IsPiloting);
            yield return new WaitForSeconds(0.3f);
            yield return Shot("22-robot-commandes");
            pilot.enabled = false; // le test tient les commandes, sans caméra automatique
            pilot.Suit.Move = new Vector2(0.3f, 1f);
            yield return new WaitForSeconds(1f);
            pilot.enabled = true;
            yield return null;
            yield return Shot("23-robot-marche");
            var field = typeof(ExosuitPilot).GetField("firstPerson", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            field.SetValue(pilot, true);
            yield return null; yield return null;
            yield return Shot("24-robot-cockpit");
            field.SetValue(pilot, false);
            yield return null;
            pilot.Suit.FireHeld = true; pilot.Suit.SendMessage("Update");
            yield return Shot("25-robot-tir");
            // de face, pour juger le modèle et la pose
            pilot.enabled = false;
            var camera = Camera.main.transform;
            var suit = pilot.Suit.transform;
            camera.position = suit.position + suit.forward * 4.2f + suit.right * 2f + Vector3.up * 1.7f;
            camera.LookAt(suit.position + Vector3.up * 1.5f);
            yield return Shot("26-robot-face");
        }

        static IEnumerator FirstPerson(VehicleDriver driver, Vehicle vehicle, string name)
        {
            var field = typeof(VehicleDriver).GetField("firstPerson", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            field.SetValue(driver, true);
            yield return null; yield return null;
            yield return Shot(name);
            field.SetValue(driver, false);
            yield return null;
        }

        /// Un canvas « overlay » n'est pas rendu par Camera.Render : on l'attache à la caméra le temps du cliché.
        static IEnumerator Shot(string name, int width = 1920)
        {
            float speed = Time.timeScale;
            Time.timeScale = 0.0001f; // presque figé : 0 passerait pour une pause
            var cam = Camera.main;
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude);
            foreach (var c in canvases) if (c.isRootCanvas) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = cam.nearClipPlane + 0.01f; }
            var rt = new RenderTexture(width, 1080, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;
            yield return null;
            foreach (var t in Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsInactive.Exclude)) t.SetAllDirty();
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(width, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, 1080), 0, 0); tex.Apply();
            RenderTexture.active = null; cam.targetTexture = null;
            File.WriteAllBytes($"tools/work/cap/vehicule-{name}.jpg", tex.EncodeToJPG(88));
            Object.Destroy(rt); Object.Destroy(tex);
            foreach (var c in canvases) if (c != null && c.isRootCanvas) c.renderMode = RenderMode.ScreenSpaceOverlay;
            Time.timeScale = speed;
        }
    }
}
#endif
