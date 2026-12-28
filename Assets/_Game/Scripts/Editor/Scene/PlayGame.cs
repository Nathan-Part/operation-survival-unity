using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Runtime.Editor
{
    /// Lance le jeu depuis l'accueil, quelle que soit la scène ouverte. Appelé par JOUER.bat
    /// (-executeMethod) et par le menu Tools → Game → Jouer.
    public static class PlayGame
    {
        const string HomeScene = "Assets/_Game/Scenes/Home.unity";

        [MenuItem("Tools/Game/Jouer", priority = -100)]
        public static void Play()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            // Pas d'OpenScene : la scène ouverte (et ses modifications) reste en place.
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(HomeScene);
            MaximizeGameView();
            EditorApplication.EnterPlaymode();
        }

        /// Au démarrage de l'éditeur : attend la fin des imports et de la mise en place des fenêtres.
        public static void PlayOnStartup() => EditorApplication.update += WaitThenPlay;

        static void WaitThenPlay()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.timeSinceStartup < 5.0) return;
            EditorApplication.update -= WaitThenPlay;
            Play();
        }

        static void MaximizeGameView()
        {
            var type = System.Type.GetType("UnityEditor.GameView,UnityEditor"); // type interne d'Unity
            if (type == null) { Debug.LogWarning("PlayGame: fenêtre Game introuvable."); return; }
            var view = EditorWindow.GetWindow(type);
            // Repères de l'éditeur (icône de soleil de la lumière...) : pas dans le jeu, donc masqués.
            type.GetField("m_Gizmos", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(view, false);
            view.Focus();
            view.maximized = true;
        }
    }
}
