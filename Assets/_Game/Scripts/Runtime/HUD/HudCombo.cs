using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// HUD combo (web #29) : « xN / COMBO n » + barre de temps, pulse à chaque kill.
    public class HudCombo : MonoBehaviour
    {
        WaveManager waves;
        GameObject panel;
        Text multText;
        Text countText;
        RectTransform barFill;
        int lastCount;
        float pulseUntil = -1f;

        public void Init(RectTransform root, WaveManager waves)
        {
            this.waves = waves;
            var container = HudBuild.MakeCentered(root, "ComboHud");
            container.anchorMin = container.anchorMax = new Vector2(0.5f, 1f);
            container.anchoredPosition = new Vector2(0f, -100f); // sous la bannière de vague
            var frame = HudBuild.MakeImage(container, Color.white, "Frame");
            HudBuild.Bevel(frame, new Color(0.07f, 0.078f, 0.105f, 0.92f), HudBuild.Violet);
            frame.rectTransform.sizeDelta = new Vector2(102f, 82f);

            multText = HudBuild.MakeText(container, "", 38, TextAnchor.MiddleCenter, "Mult");
            multText.rectTransform.anchoredPosition = new Vector2(0f, 14f);
            multText.rectTransform.sizeDelta = new Vector2(100f, 44f);
            multText.color = HudBuild.Violet;

            countText = HudBuild.MakeText(container, "", 17, TextAnchor.MiddleCenter, "Count");
            countText.color = HudBuild.Muted;
            countText.rectTransform.anchoredPosition = new Vector2(0f, -14f);
            countText.rectTransform.sizeDelta = new Vector2(100f, 22f);

            var barBack = HudBuild.MakeImage(container, HudBuild.Track, "BarBack");
            barBack.rectTransform.anchoredPosition = new Vector2(0f, -30f);
            barBack.rectTransform.sizeDelta = new Vector2(56f, 4f);
            var fillImage = HudBuild.MakeImage(barBack.rectTransform, HudBuild.Violet, "BarFill");
            fillImage.rectTransform.anchorMin = Vector2.zero;
            fillImage.rectTransform.anchorMax = Vector2.one;
            fillImage.rectTransform.sizeDelta = Vector2.zero;
            barFill = fillImage.rectTransform;

            panel = container.gameObject;
            panel.SetActive(false);
        }

        void Update()
        {
            if (waves == null) return;
            var combo = waves.Combo;
            if (combo.Count <= 0)
            {
                if (panel.activeSelf) panel.SetActive(false);
                lastCount = 0;
                return;
            }
            if (!panel.activeSelf) panel.SetActive(true);
            if (combo.Count != lastCount)
            {
                lastCount = combo.Count;
                pulseUntil = Time.unscaledTime + 0.24f; // web: pulse 240 ms
            }
            multText.text = "x" + combo.Multiplier;
            countText.text = "COMBO " + combo.Count;
            barFill.anchorMax = new Vector2(combo.TimeFrac(Time.time), 1f);
            float scale = Time.unscaledTime < pulseUntil ? 1.15f : 1f;
            panel.transform.localScale = Vector3.one * scale;
        }
    }
}
