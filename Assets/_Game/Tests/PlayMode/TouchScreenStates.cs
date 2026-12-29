#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Game.Runtime.PlayTests
{
    /// Met l'écran tactile dans chacun de ses états, HUD rempli au maximum. Partagé par le test de chevauchement et les captures.
    internal class TouchScreenStates
    {
        public static readonly string[] All = { "pied", "plein", "choix", "bete", "raptor", "robot", "voiture", "helico" };
        const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;

        Touchscreen screen;
        VehicleDriver driver; PlayerHealth health; HudController hud; MetaProgress meta;

        public void Plug() { Time.timeScale = 1f; screen = InputSystem.AddDevice<Touchscreen>(); }
        public void Unplug() { Time.timeScale = 1f; if (screen != null) InputSystem.RemoveDevice(screen); screen = null; }

        public static IEnumerator Open(string scene)
        {
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode($"Assets/_Game/Scenes/{scene}.unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            Assert.IsNotNull(MetaProgress.PathOverride, "sauvegarde du joueur protégée");
            var waves = Object.FindAnyObjectByType<WaveManager>();
            waves.enabled = false; waves.StopAllCoroutines();
        }

        public IEnumerator Enter(string state)
        {
            yield return Open("Orion");
            driver = Object.FindAnyObjectByType<VehicleDriver>();
            health = driver.GetComponent<PlayerHealth>();
            health.incomingMult = 0f;
            hud = Object.FindAnyObjectByType<HudController>();
            meta = Object.FindAnyObjectByType<MetaProgress>();
            foreach (var c in GameContext.Instance.database.consumables) if (c != null) meta.Data.consumables[c.key] = 12;
            yield return null; yield return null;
            var powerups = driver.GetComponent<PowerUpRuntime>();
            switch (state)
            {
                case "choix": Press("grenade-type"); break;
                case "bete": powerups.Activate(BeastForm.Id, 10f, false); break;
                case "raptor": Assert.IsTrue(driver.GetComponent<RaptorRide>().TrySummon()); break;
                case "voiture": driver.Enter(Object.FindObjectsByType<Vehicle>(FindObjectsInactive.Exclude).First(v => v.kind == VehicleKind.Car)); break;
                case "helico": driver.Enter(Object.FindObjectsByType<Vehicle>(FindObjectsInactive.Exclude).First(v => v.kind != VehicleKind.Car)); break;
                case "robot":
                    var motor = driver.GetComponent<PlayerMotor>(); var weapon = Object.FindAnyObjectByType<WeaponController>();
                    var pilot = motor.GetComponent<ExosuitPilot>();
                    if (pilot == null)
                        pilot = ExosuitPilot.Install(motor, health, weapon, PlayerMount.For(motor, motor.GetComponent<PlayerLook>(), health, weapon,
                            motor.GetComponent<PlayerViewController>(), motor.GetComponent<PlayerDance>(), motor.GetComponentInChildren<PlayerAvatar>()),
                            Object.FindAnyObjectByType<WaveManager>(), hud, UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Vehicles/exosuit-mk2.glb"));
                    Assert.IsTrue(pilot.TryCall(), "pas de place pour le robot");
                    yield return new WaitForSeconds(2.2f);
                    pilot.Board();
                    Assert.IsTrue(pilot.IsPiloting);
                    break;
            }
            yield return new WaitForSeconds(0.3f);
            Fill(state);
            yield return null; yield return null;
            var streaks = Object.FindAnyObjectByType<TouchStreaks>();
            foreach (string key in driver.GetComponent<LoadoutController>().Model.Selected)
                Assert.AreEqual(state == "pied" || state == "plein", streaks.IsVisible(key), "bouton de série : " + key); // prêtes : seulement à pied, hors choix de grenade
        }

        void Press(string button) => ExecuteEvents.Execute(Object.FindAnyObjectByType<TouchGrenades>().transform.Find("Button_" + button).gameObject,
            new PointerEventData(EventSystem.current), ExecuteEvents.pointerDownHandler);

        /// Vague, jauges et crédits partout ; hors « pied » et « choix », tous les messages à la fois, avec les textes les plus longs.
        void Fill(string state)
        {
            bool crowded = state != "pied" && state != "choix", aboard = PlayerMount.Carrier != null, vehicle = aboard && state != "raptor";
            meta.Data.money = 1234567;
            typeof(HudController).GetField("lastWave", Hidden).SetValue(hud, 24);
            typeof(HudController).GetField("lastAlive", Hidden).SetValue(hud, 34);
            typeof(HudController).GetMethod("RefreshWaveText", Hidden).Invoke(hud, null);
            var loadout = driver.GetComponent<LoadoutController>().Model;
            for (int i = 0; i < 200; i++) loadout.OnKill(); // jauges pleines : « PRÊT », les trois boutons de série proposés à pied
            Assert.AreEqual(3, loadout.Selected.Count);
            if (!aboard) // proposés à pied : tous les boutons de circonstance en même temps
            {
                driver.enabled = false;
                GameObject.Find("TouchControls").transform.Find("Button_Monter").gameObject.SetActive(state != "bete");
            }
            if (!aboard && state != "bete" && state != "choix") // une arme au sol en plus
            {
                var pickup = Object.FindAnyObjectByType<TouchPickup>();
                pickup.enabled = false;
                var group = pickup.transform.Find("Button_Prendre").GetComponent<CanvasGroup>();
                group.alpha = 1f; group.blocksRaycasts = true;
            }
            if (!crowded) return;
            foreach (var b in new Behaviour[] { hud, hud.GetComponent<HudBossBar>(), hud.GetComponent<HudPetBar>(), hud.GetComponent<HudCombo>(), hud.GetComponent<HudToasts>(),
                hud.GetComponent<HudCallout>(), hud.GetComponent<HudKillFeed>(), hud.GetComponent<HudPowerUps>(), driver, driver.GetComponent<ExosuitPilot>() }) if (b != null) b.enabled = false;
            int kill = 0;
            foreach (var t in hud.GetComponentsInChildren<RectTransform>(true))
            {
                var text = t.GetComponent<Text>();
                if (t.name == "BossBar" || t.name == "PetBar" || t.name == "ComboHud") t.gameObject.SetActive(true);
                else if (t.name == "Toast") Say(text, "CONTRAT TERMINÉ : 10 HEADSHOTS +250 CR");
                else if (t.name == "KillCallout") Say(text, "MULTIKILL ×5 !");
                else if (t.name.StartsWith("PowerUpLine_")) Say(text, "SECOND SOUFFLE RAVIVÉ <color=#8b5cf6>12.4 s</color>");
                else if (text != null && text.text == "" && t.parent.name == "HudCanvas" && !t.name.StartsWith("Sight")) Say(text, "128 KILLS"); // compteur de série
                else if (t.name == "KillFeedLine")
                {
                    var label = t.GetComponentInChildren<Text>(true);
                    label.text = kill++ == 0 ? "HEADSHOT · LANCE-FLAMMES" : "BERSERKER";
                    t.sizeDelta = new Vector2(label.preferredWidth + 30f, 32f);
                    t.gameObject.SetActive(true);
                }
            }
            foreach (var t in hud.GetComponentsInChildren<Text>()) if (t.transform.parent.name == "ComboHud") t.text = t.name == "Mult" ? "×2.5" : "128";
            var vehicleHud = Object.FindAnyObjectByType<VehicleHud>();
            if (vehicleHud == null) return;
            foreach (var t in vehicleHud.GetComponentsInChildren<RectTransform>(true))
                if (t.name == "VehicleWarning" && vehicle) Say(t.GetComponent<Text>(), "BATTERIE FAIBLE — 4 s");
                else if (t.name == "VehiclePrompt" && !aboard && state != "bete") { t.gameObject.SetActive(true); t.GetComponentInChildren<Text>(true).text = "TAB  MONTER DANS L'HÉLICOPTÈRE HX-47"; }
        }

        static void Say(Text text, string content) { text.text = content; text.gameObject.SetActive(true); }
    }

    /// Captures à lancer à la main : tous les états à 2340×1080 → tools/work/cap/ecran-{avant,apres}-*.png ; relevé du HUD PC → ecran-pc-*.txt
    [Explicit]
    public class TouchScreenCaptures
    {
        const string Out = "tools/work/cap";
        static string When => typeof(HudController).Assembly.GetType("Game.Runtime.TouchHudLayout") != null ? "apres" : "avant";

        [UnityTest, Timeout(600000)]
        public IEnumerator Phone()
        {
            Directory.CreateDirectory(Out);
            var states = new TouchScreenStates();
            states.Plug();
            foreach (string state in TouchScreenStates.All)
            {
                yield return states.Enter(state);
                yield return Shot($"ecran-{When}-{state}", 2340);
            }
            if (When == "apres")
                foreach (int width in new[] { 1920, 2400 })
                {
                    yield return states.Enter("plein");
                    yield return Shot($"ecran-apres-plein-{(width == 1920 ? "16-9" : "20-9")}", width);
                }
            states.Unplug();
        }

        /// Position exacte de chaque élément du HUD sans écran tactile : le fichier « après » doit être identique à « avant ».
        [UnityTest, Timeout(180000)]
        public IEnumerator Desktop()
        {
            Assert.IsNull(Touchscreen.current, "à lancer sur une machine sans écran tactile");
            yield return TouchScreenStates.Open("Orion");
            yield return new WaitForSeconds(0.5f);
            Assert.IsNull(GameObject.Find("TouchControls"));
            var lines = new List<string>();
            foreach (var root in new[] { "HudCanvas", "VehicleHud" }) Dump(GameObject.Find(root).transform, root, lines);
            File.WriteAllLines($"{Out}/ecran-pc-{When}.txt", lines);
            yield return Shot($"ecran-pc-{When}", 1920);
        }

        static void Dump(Transform t, string path, List<string> lines)
        {
            for (int i = 0; i < t.childCount; i++)
            {
                if (!(t.GetChild(i) is RectTransform r)) continue;
                string here = $"{path}/{i}";
                var text = r.GetComponent<Text>();
                lines.Add($"{here} {r.gameObject.activeSelf} {r.anchorMin} {r.anchorMax} {r.pivot} {r.anchoredPosition} {r.sizeDelta} {(text != null ? $"{text.fontSize} {text.alignment}" : "")}");
                Dump(r, here, lines);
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
            File.WriteAllBytes($"{Out}/{name}.png", tex.EncodeToPNG());
            Object.Destroy(rt); Object.Destroy(tex);
        }
    }
}
#endif
