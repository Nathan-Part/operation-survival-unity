using UnityEngine;

namespace Game.Runtime
{
    /// Petite vibration du téléphone. Sans effet sur PC et dans l'éditeur.
    public static class Haptics
    {
        public static void Short()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                vibrator.Call("vibrate", 40L);
            }
            catch (AndroidJavaException) { Handheld.Vibrate(); } // cite Handheld : Unity ajoute la permission VIBRATE au jeu
#elif UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }
}
