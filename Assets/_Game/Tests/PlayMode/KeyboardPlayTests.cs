using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    /// Touches réellement enfoncées dans une vraie partie : « digit1 » n'existe pas dans l'Input System,
    /// les danses et le chien ne répondaient donc jamais, sans aucune erreur.
    public class KeyboardPlayTests
    {
        [UnityTest]
        public IEnumerator EveryKeyExists_AndDanceKeyDances()
        {
            var settings = InputSystem.settings;
            var background = settings.backgroundBehavior; var editor = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                SceneManager.LoadScene("Slice");
                yield return null; yield return null;
                var paths = InputSystem.ListEnabledActions().SelectMany(a => a.bindings).Select(b => b.effectivePath)
                    .Where(p => p != null && p.StartsWith("<Keyboard>")).Distinct().ToList();
                Assert.Greater(paths.Count, 20);
                foreach (var path in paths)
                    Assert.IsNotNull(InputControlPath.TryFindControl(keyboard, path), $"touche inconnue : {path}");

                var dance = Object.FindAnyObjectByType<PlayerDance>();
                var view = Object.FindAnyObjectByType<PlayerViewController>();
                view.SetMode(ViewMode.First);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Digit1));
                yield return null; yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                Assert.IsTrue(dance.IsDancing, "la touche 1 ne lance pas la danse");
                Assert.AreEqual(ViewMode.Third, view.Mode);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                yield return null; yield return null; yield return null;
                Assert.IsFalse(dance.IsDancing, "bouger doit arrêter la danse");
                Assert.AreEqual(ViewMode.First, view.Mode);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                settings.backgroundBehavior = background; settings.editorInputBehaviorInPlayMode = editor;
            }
        }
    }
}
