#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    /// Boutons tactiles grenade et trousse de soin, dans la vraie scène, écran tactile simulé et sauvegarde isolée.
    public class TouchGrenadePlayTests
    {
        Touchscreen screen;
        InputSettings.BackgroundBehavior background;
        InputSettings.EditorInputBehaviorInPlayMode editor;
        ConsumableThrower thrower; MetaProgress meta; TouchGrenades touch; PlayerHealth health;

        [UnitySetUp]
        public IEnumerator Plug()
        {
            Time.timeScale = 1f;
            var s = InputSystem.settings;
            background = s.backgroundBehavior; editor = s.editorInputBehaviorInPlayMode;
            s.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            s.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            yield return null;
        }

        [TearDown]
        public void Unplug()
        {
            Time.timeScale = 1f;
            if (screen != null) InputSystem.RemoveDevice(screen);
            screen = null;
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editor;
        }

        IEnumerator Load(string scene = "Slice", bool withScreen = true)
        {
            if (withScreen) screen = InputSystem.AddDevice<Touchscreen>();
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode($"Assets/_Game/Scenes/{scene}.unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            Assert.IsNotNull(MetaProgress.PathOverride, "sauvegarde du joueur protégée");
            thrower = Object.FindAnyObjectByType<ConsumableThrower>();
            meta = Object.FindAnyObjectByType<MetaProgress>();
            health = thrower.GetComponent<PlayerHealth>();
            health.incomingMult = 0f;
            var waves = Object.FindAnyObjectByType<WaveManager>();
            waves.enabled = false; waves.StopAllCoroutines(); // pas d'ennemi : rien d'autre ne change vie et stocks
            touch = Object.FindAnyObjectByType<TouchGrenades>();
            Stock(0);
            yield return null; yield return null;
        }

        void Stock(int n)
        {
            foreach (var g in TouchGrenades.Grenades) meta.Data.consumables[g.key] = n;
            meta.Data.consumables[TouchGrenades.MedkitKey] = n;
        }

        IEnumerator Tap(string name, int heldFrames = 2)
        {
            var button = touch.transform.Find("Button_" + name).gameObject;
            Assert.IsTrue(button.GetComponent<CanvasGroup>().blocksRaycasts, name + " doit être touchable");
            var data = new PointerEventData(EventSystem.current);
            ExecuteEvents.Execute(button, data, ExecuteEvents.pointerDownHandler);
            for (int i = 0; i < heldFrames; i++) yield return null;
            ExecuteEvents.Execute(button, data, ExecuteEvents.pointerUpHandler);
            yield return null; yield return null;
        }

        static int InFlight => Object.FindObjectsByType<ThrownProjectile>(FindObjectsInactive.Exclude).Length;

        [UnityTest, Timeout(60000)]
        public IEnumerator Medkit_OneTapOneUse_ThenHidden()
        {
            yield return Load();
            Assert.IsFalse(touch.MedkitVisible, "sans stock");
            meta.Data.consumables[TouchGrenades.MedkitKey] = 2;
            health.shield = null; health.incomingMult = 1f; health.TakeDamage(80f); health.incomingMult = 0f;
            yield return null; yield return null;
            float before = health.Health;
            yield return Tap(TouchGrenades.MedkitKey, 20);
            Assert.AreEqual(1, meta.Data.consumables[TouchGrenades.MedkitKey], "un appui, même long, une seule trousse");
            Assert.Greater(health.Health, before);
            health.Heal(1000f);
            yield return Tap(TouchGrenades.MedkitKey);
            Assert.AreEqual(1, meta.Data.consumables[TouchGrenades.MedkitKey], "vie pleine : rien n'est dépensé au tactile non plus");
            health.incomingMult = 1f; health.TakeDamage(60f); health.incomingMult = 0f;
            yield return Tap(TouchGrenades.MedkitKey);
            Assert.AreEqual(0, meta.Data.consumables[TouchGrenades.MedkitKey]);
            Assert.IsFalse(touch.MedkitVisible, "masqué à zéro");
            meta.Data.consumables[TouchGrenades.MedkitKey] = 1;
            thrower.Hardcore = true;
            yield return null; yield return null;
            Assert.IsFalse(touch.MedkitVisible, "désactivée en hardcore, comme au clavier");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Grenade_OneTapOneThrow_ThenHidden()
        {
            yield return Load();
            Assert.IsFalse(touch.ThrowVisible, "sans stock");
            meta.Data.consumables["frag"] = 2;
            yield return null; yield return null;
            Assert.AreEqual("frag", touch.Selected);
            yield return Tap("lancer-frag", 20);
            Assert.AreEqual(1, meta.Data.consumables["frag"], "un appui, même long, une seule grenade");
            Assert.AreEqual(1, InFlight);
            yield return Tap("lancer-frag");
            Assert.AreEqual(0, meta.Data.consumables["frag"]);
            Assert.IsFalse(touch.ThrowVisible, "masqué quand il n'y a plus aucune grenade");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Choice_SelectsWithoutThrowing_ThenThrowsOnlyThatType()
        {
            yield return Load();
            Stock(2);
            yield return null; yield return null;
            foreach (var g in TouchGrenades.Grenades)
            {
                if (touch.Selected != g.key)
                {
                    yield return Tap("grenade-type");
                    Assert.IsTrue(touch.ChoiceOpen);
                    int flying = InFlight;
                    yield return Tap("choix-" + g.key);
                    Assert.IsFalse(touch.ChoiceOpen, "le choix se referme");
                    Assert.LessOrEqual(InFlight, flying, "choisir ne lance pas");
                }
                Assert.AreEqual(g.key, touch.Selected);
                var before = TouchGrenades.Grenades.ToDictionary(x => x.key, x => meta.Data.consumables[x.key]);
                yield return Tap("lancer-" + g.key);
                foreach (var x in TouchGrenades.Grenades)
                    Assert.AreEqual(before[x.key] - (x.key == g.key ? 1 : 0), meta.Data.consumables[x.key], $"{g.key} lancée : stock de {x.key}");
            }
            Assert.AreEqual(2, meta.Data.consumables[TouchGrenades.MedkitKey]);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator EmptyType_StaysSelectedGreyed_AndIsNotOffered()
        {
            yield return Load();
            meta.Data.consumables["frag"] = 1;
            meta.Data.consumables["smoke"] = 1;
            yield return null; yield return null;
            yield return Tap("lancer-frag");
            Assert.AreEqual("frag", touch.Selected, "pas de changement d'office");
            Assert.IsTrue(touch.ThrowVisible);
            Assert.Less(touch.transform.Find("Button_lancer-frag").GetComponent<CanvasGroup>().alpha, 0.5f, "grisé");
            yield return Tap("lancer-frag");
            Assert.AreEqual(1, meta.Data.consumables["smoke"], "un type épuisé ne lance rien d'autre");
            yield return Tap("grenade-type");
            Assert.IsFalse(touch.transform.Find("Button_choix-frag").GetComponent<CanvasGroup>().blocksRaycasts);
            yield return Tap("choix-smoke");
            yield return Tap("lancer-smoke");
            Assert.AreEqual(0, meta.Data.consumables["smoke"]);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator SimulatedKeys_BelongToOneActionOnly()
        {
            yield return Load();
            var bound = InputSystem.ListEnabledActions().SelectMany(a => a.bindings.Select(b => (a.name, b.effectivePath))).ToList();
            foreach (string path in TouchGrenades.Grenades.Select(g => g.path).Append(TouchGrenades.MedkitPath))
                Assert.AreEqual(1, bound.Where(b => b.effectivePath == path).Select(b => b.name).Distinct().Count(), path);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator WithoutTouchscreen_NothingIsCreated()
        {
            if (Touchscreen.current != null) Assert.Ignore("cette machine a un écran tactile");
            yield return Load(withScreen: false);
            Assert.IsNull(touch);
            Assert.IsNull(Object.FindAnyObjectByType<TouchGadgets>());
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Aboard_ButtonsHide_ThenComeBack()
        {
            yield return Load("Orion");
            Stock(2);
            yield return null; yield return null;
            Assert.IsTrue(touch.MedkitVisible && touch.ThrowVisible);
            var driver = Object.FindAnyObjectByType<VehicleDriver>();
            driver.Enter(Object.FindObjectsByType<Vehicle>(FindObjectsInactive.Exclude).First(v => v.kind == VehicleKind.Car));
            yield return null; yield return null;
            Assert.IsFalse(touch.MedkitVisible || touch.ThrowVisible, "en voiture");
            Assert.IsTrue(driver.TryLeave());
            yield return null; yield return null;
            Assert.IsTrue(touch.MedkitVisible && touch.ThrowVisible, "de retour à pied");
            var ride = thrower.GetComponent<RaptorRide>();
            Assert.IsTrue(ride.TrySummon());
            yield return null; yield return null;
            Assert.IsFalse(touch.MedkitVisible || touch.ThrowVisible, "sur le raptor");
            ride.End();
            yield return null; yield return null;
            Assert.IsTrue(touch.MedkitVisible && touch.ThrowVisible);
        }
    }
}
#endif
