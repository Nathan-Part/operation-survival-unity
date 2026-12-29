#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    /// Trousse de soin au clavier (Z) : jamais dépensée quand la vie est pleine ; usage normal et hardcore inchangés.
    public class MedkitPlayTests
    {
        Keyboard keyboard;
        InputSettings.BackgroundBehavior background;
        InputSettings.EditorInputBehaviorInPlayMode editor;
        ConsumableThrower thrower; MetaProgress meta; PlayerHealth health;
        string said;
        void Hear(string text) => said = text;

        [UnitySetUp]
        public IEnumerator Load()
        {
            Time.timeScale = 1f;
            var s = InputSystem.settings;
            background = s.backgroundBehavior; editor = s.editorInputBehaviorInPlayMode;
            s.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            s.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Slice.unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
            yield return null; yield return null;
            Assert.IsNotNull(MetaProgress.PathOverride, "sauvegarde du joueur protégée");
            thrower = Object.FindAnyObjectByType<ConsumableThrower>();
            meta = Object.FindAnyObjectByType<MetaProgress>();
            health = thrower.GetComponent<PlayerHealth>();
            var waves = Object.FindAnyObjectByType<WaveManager>();
            waves.enabled = false; waves.StopAllCoroutines();
            health.shield = null;
            meta.Data.consumables["medkit"] = 2;
            said = null;
            CalloutEvents.Show += Hear;
        }

        [TearDown]
        public void Unplug()
        {
            CalloutEvents.Show -= Hear;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editor;
        }

        IEnumerator PressZ()
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Z)); yield return null; yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null; yield return null;
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator FullHealth_KeepsTheMedkit_AndSaysWhy()
        {
            Assert.AreEqual(health.MaxHealth, health.Health);
            yield return PressZ();
            Assert.AreEqual(2, meta.Data.consumables["medkit"], "vie pleine : rien n'est dépensé");
            Assert.AreEqual("VIE DÉJÀ PLEINE", said);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Wounded_HealsThirty_AndSpendsOne()
        {
            health.TakeDamage(60f);
            float before = health.Health;
            yield return PressZ();
            Assert.AreEqual(1, meta.Data.consumables["medkit"]);
            Assert.That(health.Health, Is.InRange(before + 30f, before + 32f), "30 PV, à la régénération près");
            Assert.IsNull(said);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator SlightlyWounded_StillHealsUpToTheMax()
        {
            health.TakeDamage(5f);
            yield return PressZ();
            Assert.AreEqual(1, meta.Data.consumables["medkit"], "blessé, même peu : la trousse sert");
            Assert.AreEqual(health.MaxHealth, health.Health);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Hardcore_StaysDisabled()
        {
            thrower.Hardcore = true;
            health.TakeDamage(60f);
            float before = health.Health;
            yield return PressZ();
            Assert.AreEqual(2, meta.Data.consumables["medkit"]);
            Assert.Less(health.Health, before + 5f);
            Assert.IsNull(said, "aucun nouveau message en hardcore");
        }
    }
}
#endif
