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

namespace Game.Runtime.PlayTests
{
    /// Les sept séries de points au doigt, dans la vraie scène, écran tactile simulé et sauvegarde isolée.
    public class StreakTouchPlayTests
    {
        static readonly string[] All = { "turret", "mine", "airstrike", "carepackage", "dog", "raptor", "exosuit" };

        Touchscreen screen;
        InputSettings.BackgroundBehavior background;
        InputSettings.EditorInputBehaviorInPlayMode editor;
        TouchStreaks touch; LoadoutController loadout; WaveManager waves;

        [SetUp]
        public void Plug()
        {
            Time.timeScale = 1f;
            TestPulse.Begin();
            var s = InputSystem.settings;
            background = s.backgroundBehavior; editor = s.editorInputBehaviorInPlayMode;
            s.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            s.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }

        [TearDown]
        public void Unplug()
        {
            Time.timeScale = 1f;
            if (screen != null) InputSystem.RemoveDevice(screen);
            screen = null;
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editor;
            if (MetaProgress.PathOverride != null) File.Delete(MetaProgress.PathOverride);
        }

        IEnumerator Load(params string[] chosen)
        {
            Assert.IsNotNull(MetaProgress.PathOverride, "jamais la vraie sauvegarde");
            var save = new SaveData { selectedLoadout = chosen.ToList() };
            save.settings.defaultView = "third";
            File.WriteAllText(MetaProgress.PathOverride, SaveMigration.ToJson(save));
            screen = InputSystem.AddDevice<Touchscreen>();
            SceneManager.LoadScene("Slice");
            yield return null; yield return null;
            touch = Object.FindAnyObjectByType<TouchStreaks>();
            loadout = Object.FindAnyObjectByType<LoadoutController>();
            loadout.GetComponent<PlayerHealth>().incomingMult = 0f;
            waves = Object.FindAnyObjectByType<WaveManager>();
            waves.enabled = false; waves.StopAllCoroutines();
            foreach (var barrel in Object.FindObjectsByType<ExplosiveBarrel>(FindObjectsInactive.Exclude)) Object.Destroy(barrel.gameObject);
            yield return new WaitForSeconds(0.3f);
        }

        void Fill(int points) { for (int i = 0; i < points / LoadoutModel.PointsPerKill; i++) loadout.Model.OnKill(); }
        GameObject Button(string key) => touch.transform.Find("Button_serie-" + key).gameObject;
        PointerEventData Finger(string key, Vector2 shift) => new PointerEventData(EventSystem.current)
            { position = RectTransformUtility.WorldToScreenPoint(null, Button(key).transform.position) + shift };

        IEnumerator Tap(string key)
        {
            Assert.IsTrue(Button(key).GetComponent<CanvasGroup>().blocksRaycasts, key + " doit être touchable");
            var data = Finger(key, Vector2.zero);
            ExecuteEvents.Execute(Button(key), data, ExecuteEvents.pointerDownHandler);
            yield return null; yield return null;
            ExecuteEvents.Execute(Button(key), data, ExecuteEvents.pointerUpHandler);
            yield return null; yield return null;
        }

        static bool Present(string key)
        {
            switch (key)
            {
                case "turret": return Object.FindAnyObjectByType<Turret>() != null;
                case "mine": return Object.FindAnyObjectByType<ProximityMine>() != null;
                case "airstrike": return Object.FindAnyObjectByType<BlastEffect>() != null;
                case "carepackage": return Object.FindAnyObjectByType<CarePackage>() != null;
                case "dog": return Object.FindAnyObjectByType<PetController>() != null;
                case "raptor": return Object.FindAnyObjectByType<RaptorRide>().IsRiding;
                default: return Object.FindAnyObjectByType<Exosuit>() != null;
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator EachStreak_HiddenThenReady_OneTapTriggersIt([ValueSource(nameof(All))] string key)
        {
            yield return Load(new[] { key }.Concat(All.Where(k => k != key)).Take(3).ToArray());
            Assert.IsFalse(touch.IsVisible(key), "jauge vide : pas de bouton");
            Assert.Greater(Button(key).GetComponent<CanvasGroup>().alpha, 0.5f, "petite jauge visible");
            Assert.IsFalse(Button(key).GetComponent<CanvasGroup>().blocksRaycasts, "le doigt la traverse : la visée continue");
            var cost = GameContext.Instance.database.economyConfig.loadoutThresholds;
            int price = key == "turret" ? cost.turret : key == "mine" ? cost.mine : key == "airstrike" ? cost.airstrike : key == "carepackage" ? cost.carepackage
                : key == "dog" ? cost.dog : key == "raptor" ? cost.raptor : cost.exosuit;
            Fill(price - LoadoutModel.PointsPerKill);
            yield return null; yield return null;
            Assert.IsFalse(touch.IsVisible(key), "une élimination trop tôt");
            Fill(LoadoutModel.PointsPerKill);
            yield return null; yield return null;
            Assert.IsTrue(touch.IsVisible(key), "prête : le bouton apparaît");
            Assert.IsFalse(Present(key));
            yield return Tap(key);
            if (key == "airstrike") yield return new WaitForSeconds(1.2f);
            Assert.IsTrue(Present(key), "un appui déclenche " + key);
            Assert.AreEqual(0f, loadout.Model.Fill(key), "les points sont dépensés");
            Assert.IsFalse(touch.IsVisible(key), "le bouton s'en va");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator FourStates_OneSoundAndOneVibrationPerReady()
        {
            yield return Load("raptor", "turret", "mine");
            int buzz = 0;
            touch.Vibrate = () => buzz++;
            var model = loadout.Model; var gauge = touch.Gauge("raptor");
            Assert.AreEqual((StreakState.Charging, 0f, "1500"), (gauge.State, gauge.Shown, touch.TextOf("raptor")), "vide");

            // Le doigt posé sur la jauge atteint la zone de visée, pas un bouton.
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(Finger("raptor", Vector2.zero), hits);
            Assert.AreEqual("LookArea", hits.Count > 0 ? hits[0].gameObject.name : "rien");

            Fill(700);
            yield return null; yield return null;
            Assert.AreEqual(700f / 1500f, gauge.Shown, 0.001f);
            Assert.AreEqual("800", touch.TextOf("raptor"), "moitié : points qui manquent");
            Assert.AreEqual(1, buzz, "la mine (600) est prête");
            Assert.AreEqual(0, gauge.ReadyMoments);

            Fill(800);
            yield return null; yield return null;
            Assert.AreEqual((StreakState.Ready, 1f, "Raptor"), (gauge.State, gauge.Shown, touch.TextOf("raptor")), "prêt");
            yield return new WaitForSeconds(1.5f);
            Fill(500);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(1, gauge.ReadyMoments, "un seul son");
            Assert.AreEqual(3, buzz, "une vibration par série");

            model.Lock("raptor"); model.Reset("raptor");
            Fill(300);
            yield return null; yield return null;
            Assert.AreEqual((StreakState.NextWave, "VAGUE SUIVANTE"), (gauge.State, touch.TextOf("raptor")));
            Assert.AreEqual(0.2f, gauge.Shown, 0.001f, "la jauge continue de se remplir");
            Fill(1500);
            yield return null; yield return null;
            Assert.AreEqual(StreakState.NextWave, gauge.State);
            Assert.AreEqual(1, gauge.ReadyMoments);
            Assert.IsFalse(touch.IsVisible("raptor"));
            model.Unlock("raptor");
            yield return null; yield return null;
            Assert.AreEqual(2, gauge.ReadyMoments, "nouvelle vague : prête une deuxième fois");
            Assert.IsTrue(touch.IsVisible("raptor"));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Desktop_ShowsTheFourStates_AndTheKey()
        {
            File.WriteAllText(MetaProgress.PathOverride, SaveMigration.ToJson(new SaveData { selectedLoadout = new List<string> { "raptor", "turret", "mine" } }));
            SceneManager.LoadScene("Slice");
            yield return null; yield return null;
            Assert.IsNull(Object.FindAnyObjectByType<TouchStreaks>());
            loadout = Object.FindAnyObjectByType<LoadoutController>();
            var hud = Object.FindAnyObjectByType<HudLoadout>(); var gauge = hud.Gauge("raptor");
            Assert.AreEqual("ENCORE 1500", hud.StatusOf("raptor"));
            Assert.AreEqual("5", GameObject.Find("Key_raptor").GetComponentInChildren<UnityEngine.UI.Text>().text);
            Fill(700); yield return null; yield return null;
            Assert.AreEqual((StreakState.Charging, "ENCORE 800"), (gauge.State, hud.StatusOf("raptor")));
            Fill(800); yield return null; yield return null;
            Assert.AreEqual((StreakState.Ready, "PRÊT", 1), (gauge.State, hud.StatusOf("raptor"), gauge.ReadyMoments));
            loadout.Model.Lock("raptor"); loadout.Model.Reset("raptor"); yield return null; yield return null;
            Assert.AreEqual((StreakState.NextWave, "VAGUE SUIVANTE"), (gauge.State, hud.StatusOf("raptor")));
            foreach (var key in All) Assert.IsNotNull(StreakGauge.Icon(key), "icône " + key);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Airstrike_ShowsItsCircle_AndSlidingOffCancels()
        {
            yield return Load("airstrike", "turret", "mine");
            Fill(1800);
            yield return null; yield return null;
            var button = Button("airstrike");
            ExecuteEvents.Execute(button, Finger("airstrike", Vector2.zero), ExecuteEvents.pointerDownHandler);
            yield return null;
            var ring = GameObject.Find("StrikeRing").GetComponent<LineRenderer>();
            Assert.IsTrue(ring.enabled, "cercle au sol tant que le doigt est posé");
            Assert.IsTrue(loadout.Model.IsReady("airstrike"), "rien n'est dépensé en visant");
            var away = Finger("airstrike", new Vector2(-Screen.width * 0.4f, 0f));
            ExecuteEvents.Execute(button, away, ExecuteEvents.dragHandler);
            yield return null;
            Assert.IsFalse(ring.enabled);
            ExecuteEvents.Execute(button, away, ExecuteEvents.pointerUpHandler);
            yield return new WaitForSeconds(1.3f);
            Assert.IsTrue(loadout.Model.IsReady("airstrike"), "annulée : rien n'est dépensé");
            Assert.IsFalse(Present("airstrike"));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Buttons_LeaveTheWayAboard_WhenChoosingAGrenade_AndWhenDead()
        {
            yield return Load("turret", "mine", "raptor");
            Fill(3000);
            foreach (var g in TouchGrenades.Grenades) Object.FindAnyObjectByType<MetaProgress>().Data.consumables[g.key] = 2;
            yield return null; yield return null;
            Assert.IsTrue(touch.IsVisible("turret") && touch.IsVisible("mine") && touch.IsVisible("raptor"));
            var type = touch.transform.Find("Button_grenade-type").gameObject;
            ExecuteEvents.Execute(type, new PointerEventData(EventSystem.current), ExecuteEvents.pointerDownHandler);
            yield return null; yield return null;
            Assert.IsFalse(touch.IsVisible("turret") || touch.IsVisible("mine") || touch.IsVisible("raptor"), "place au choix de la grenade");
            ExecuteEvents.Execute(type, new PointerEventData(EventSystem.current), ExecuteEvents.pointerDownHandler);
            yield return null; yield return null;
            yield return Tap("raptor");
            var ride = Object.FindAnyObjectByType<RaptorRide>();
            Assert.IsTrue(ride.IsRiding);
            Assert.IsFalse(touch.IsVisible("turret") || touch.IsVisible("mine"), "en selle");
            Assert.IsTrue(touch.transform.Find("Button_Descendre").gameObject.activeSelf);
            ride.End();
            yield return null; yield return null;
            Assert.IsTrue(touch.IsVisible("turret"));
            Assert.IsFalse(touch.transform.Find("Button_Descendre").gameObject.activeSelf);
            var health = loadout.GetComponent<PlayerHealth>();
            health.DisableSecondWind(); health.incomingMult = 1f;
            health.TakeDamage(100000f);
            yield return null; yield return null;
            Assert.IsFalse(touch.IsVisible("turret") || touch.IsVisible("mine"), "mort");
        }
    }
}
#endif
