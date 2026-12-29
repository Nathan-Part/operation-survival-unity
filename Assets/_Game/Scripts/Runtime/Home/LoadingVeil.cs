using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// Prolonge l'écran de chargement de l'accueil dans la carte : le décor se dessine derrière, partie gelée,
    /// jusqu'à ce que ses matières soient prêtes. Sans lui, l'éditeur montre la carte en bleu pendant
    /// qu'il compile les shaders (couleur d'attente d'Unity).
    public class LoadingVeil : MonoBehaviour
    {
        const int SteadyFrames = 10;     // images d'affilée sans compilation
        const float MaxSeconds = 60f;    // ne jamais bloquer la partie
        const float FadeSeconds = 0.25f;

        /// Compilation de shaders en cours ? (éditeur seulement ; remplaçable par les tests)
        public static Func<bool> Compiling = DefaultCompiling;

        CanvasGroup group;
        float elapsed;
        int steady;
        bool fading;

        public static bool DefaultCompiling()
        {
#if UNITY_EDITOR
            return UnityEditor.ShaderUtil.anythingCompiling;
#else
            return false;
#endif
        }

        public static LoadingVeil Show()
        {
            var go = new GameObject("LoadingVeil");
            DontDestroyOnLoad(go);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            var veil = go.AddComponent<LoadingVeil>();
            veil.group = go.AddComponent<CanvasGroup>();
            var root = (RectTransform)go.transform;
            var back = HudBuild.MakeImage(HudBuild.Fullscreen(root, "Back"), new Color(0.024f, 0.027f, 0.047f), "Fill").rectTransform;
            back.anchorMin = Vector2.zero; back.anchorMax = Vector2.one; back.sizeDelta = Vector2.zero;
            var label = HudBuild.MakeText(HudBuild.MakeCentered(root, "Label"), "Chargement du décor…", 36, TextAnchor.MiddleCenter);
            label.rectTransform.sizeDelta = new Vector2(900f, 60f);
            return veil;
        }

        void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            if (!fading)
            {
                Time.timeScale = 0f; // pas de vague ni de dégâts derrière le voile
                steady = Compiling() ? 0 : steady + 1;
                if (steady < SteadyFrames && elapsed < MaxSeconds) return;
                fading = true;
                Time.timeScale = 1f;
            }
            group.alpha -= Time.unscaledDeltaTime / FadeSeconds;
            if (group.alpha <= 0f) Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (!fading) Time.timeScale = 1f;
        }
    }
}
