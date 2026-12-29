#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    /// Boutons tactiles des gadgets, dans la vraie scène, avec un écran tactile simulé et une sauvegarde isolée.
    public class TouchGadgetPlayTests
    {
        Touchscreen screen;
        InputSettings.BackgroundBehavior background;
        InputSettings.EditorInputBehaviorInPlayMode editor;
        ConsumableThrower thrower; MetaProgress meta; TouchGadgets touch;

        [UnitySetUp]
        public IEnumerator LoadWithTouchscreen()
        {
            Time.timeScale = 1f;
            var s = InputSystem.settings;
            background = s.backgroundBehavior; editor = s.editorInputBehaviorInPlayMode;
            s.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            s.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            screen = InputSystem.AddDevice<Touchscreen>();
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Slice.unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            Assert.IsNotNull(MetaProgress.PathOverride, "sauvegarde du joueur protégée");
            thrower = Object.FindAnyObjectByType<ConsumableThrower>();
            meta = Object.FindAnyObjectByType<MetaProgress>();
            touch = Object.FindAnyObjectByType<TouchGadgets>();
            Assert.IsNotNull(touch, "boutons créés avec un écran tactile");
            foreach (var key in GadgetController.Keys) meta.Data.consumables[key] = 0;
            yield return null;
        }

        [TearDown]
        public void Unplug()
        {
            InputSystem.RemoveDevice(screen);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editor;
        }

        IEnumerator Tap(string key)
        {
            var button = touch.transform.Find("Button_" + key).gameObject;
            var data = new PointerEventData(EventSystem.current);
            ExecuteEvents.Execute(button, data, ExecuteEvents.pointerDownHandler);
            yield return null; yield return null;
            ExecuteEvents.Execute(button, data, ExecuteEvents.pointerUpHandler);
            yield return null; yield return null;
        }

        [UnityTest]
        public IEnumerator Buttons_ShowOnlyWithStock()
        {
            foreach (var key in GadgetController.Keys) Assert.IsFalse(touch.IsVisible(key), key + " sans stock");
            meta.Data.consumables[GadgetController.ScannerKey] = 1;
            yield return null; yield return null;
            foreach (var key in GadgetController.Keys) Assert.AreEqual(key == GadgetController.ScannerKey, touch.IsVisible(key), key);
            thrower.Hardcore = true;
            foreach (var key in GadgetController.Keys) meta.Data.consumables[key] = 1;
            yield return null; yield return null;
            Assert.IsFalse(touch.IsVisible(GadgetController.EnergyCellKey), "désactivée en hardcore");
            Assert.IsFalse(touch.IsVisible(GadgetController.RepairDroneKey), "désactivé en hardcore");
            Assert.IsTrue(touch.IsVisible(GadgetController.BeaconKey));
        }

        [UnityTest]
        public IEnumerator Tap_UsesEachGadget_ThenHidesButton()
        {
            var health = thrower.GetComponent<PlayerHealth>();
            health.shield = new ShieldModel();
            health.shield.Absorb(20f);
            foreach (var key in GadgetController.Keys) meta.Data.consumables[key] = 1;
            yield return null; yield return null;
            yield return Tap(GadgetController.EnergyCellKey);
            yield return Tap(GadgetController.RepairDroneKey);
            yield return Tap(GadgetController.ScannerKey);
            Assert.IsTrue(thrower.Gadgets.HasDrone, "le drone est sorti");
            foreach (var key in new[] { GadgetController.EnergyCellKey, GadgetController.RepairDroneKey, GadgetController.ScannerKey })
            {
                Assert.AreEqual(0, meta.Data.consumables[key], key + " dépensé une seule fois");
                Assert.IsFalse(touch.IsVisible(key), key + " masqué à zéro");
            }
            yield return Tap(GadgetController.BeaconKey);
            Assert.AreEqual(0, meta.Data.consumables[GadgetController.BeaconKey]);
            Assert.IsTrue(thrower.Gadgets.HasBeacon);
            Assert.IsTrue(touch.IsVisible(GadgetController.BeaconKey), "balise posée : le bouton reste pour revenir");
        }

        [UnityTest]
        public IEnumerator Buttons_OverlapNoOtherTouchControl()
        {
            foreach (var key in GadgetController.Keys) meta.Data.consumables[key] = 9;
            yield return null; yield return null;
            Canvas.ForceUpdateCanvases();
            var rects = new List<(string name, Rect rect)>();
            foreach (Transform child in touch.transform)
                if (child.name.StartsWith("Button_") || child.name == "MoveStick")
                {
                    var corners = new Vector3[4];
                    ((RectTransform)child).GetWorldCorners(corners);
                    rects.Add((child.name, Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y)));
                }
            foreach (var key in GadgetController.Keys)
            {
                var mine = rects.Find(r => r.name == "Button_" + key);
                foreach (var other in rects)
                    if (other.name != mine.name) Assert.IsFalse(mine.rect.Overlaps(other.rect), $"{mine.name} chevauche {other.name}");
            }
        }
    }
}
#endif
