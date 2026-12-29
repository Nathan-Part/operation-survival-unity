using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// Effets écran : voile de sang sur gros dégâts (web #74), flash de soin
    /// vert (web flashHeal 260 ms — branché sur le second wind en attendant les soins)
    /// et voile blanc plein écran de la flashbang (T8, ~2 s de fondu).
    public class HudScreenEffects : MonoBehaviour
    {
        const float HealFlashSeconds = 0.8f; // web : 260 ms plein écran ; plus long car limité à la barre de vie
        const float FlashFadeSeconds = 2f; // web: flashbang effectSeconds=2 (unity-spec/items.json)
        static readonly Color BloodColor = new Color(0.7f, 0f, 0f, 1f);
        static readonly Color HealColor = new Color(0.2f, 0.9f, 0.35f, 0.75f);
        static readonly Color FlashColor = Color.white;

        readonly BloodScreenModel blood = new BloodScreenModel();
        PlayerHealth health;
        Image bloodImage;
        Image healImage;
        Image flashImage;
        float lastHealth = -1f;
        float healHideAt = -1f;
        float flashHideAt = -1f;

        public void Init(RectTransform root, PlayerHealth health)
        {
            this.health = health;
            bloodImage = HudBuild.MakeImage(root, Color.clear, "BloodScreen");
            bloodImage.sprite = Edges();
            var rect = bloodImage.rectTransform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.sizeDelta = Vector2.zero;
            healImage = HudBuild.MakeImage(root, Color.clear, "HealFlash");
            rect = healImage.rectTransform; // lueur autour de la barre de vie : un voile plein écran cachait la scène
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(16f, 106f);
            rect.sizeDelta = new Vector2(334f, 34f);
            flashImage = HudBuild.MakeImage(root, Color.clear, "FlashbangScreen");
            rect = flashImage.rectTransform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.sizeDelta = Vector2.zero;

            health.HealthChanged += OnHealthChanged;
            health.SecondWind += OnHeal;
            CalloutEvents.Show += OnCallout; // "FLASH" : voile blanc de la flashbang (T8)
            lastHealth = health.Health;
        }

        static Sprite edges;

        /// Liseré : transparent au centre, plein dans les coins.
        static Sprite Edges()
        {
            if (edges != null) return edges;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float r = new Vector2((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f).magnitude;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, (r - 0.75f) / 0.6f)));
                }
            tex.Apply();
            return edges = Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f));
        }

        void OnHealthChanged(float current, float max)
        {
            if (lastHealth >= 0f && current < lastHealth) blood.OnDamage(lastHealth - current);
            lastHealth = current;
        }

        void OnHeal()
        {
            healImage.color = HealColor;
            healHideAt = Time.unscaledTime + HealFlashSeconds;
        }

        void OnCallout(string text)
        {
            if (text != "FLASH") return;
            flashImage.color = FlashColor;
            flashHideAt = Time.unscaledTime + FlashFadeSeconds;
        }

        void Update()
        {
            blood.Tick(Time.deltaTime);
            var c = BloodColor;
            c.a = blood.Opacity * 0.4f; // sur les bords seulement : un aplat, même léger, noyait la scène
            bloodImage.color = c;

            if (healHideAt >= 0f)
            {
                var hc = HealColor;
                hc.a *= Mathf.Clamp01((healHideAt - Time.unscaledTime) / HealFlashSeconds);
                healImage.color = hc;
                if (hc.a <= 0f) healHideAt = -1f;
            }

            if (flashHideAt >= 0f)
            {
                float remaining = flashHideAt - Time.unscaledTime;
                if (remaining <= 0f)
                {
                    flashImage.color = Color.clear;
                    flashHideAt = -1f;
                }
                else
                {
                    var fc = FlashColor;
                    fc.a = Mathf.Clamp01(remaining / FlashFadeSeconds); // fondu linéaire (~2 s)
                    flashImage.color = fc;
                }
            }
        }

        void OnDestroy()
        {
            if (health != null)
            {
                health.HealthChanged -= OnHealthChanged;
                health.SecondWind -= OnHeal;
            }
            CalloutEvents.Show -= OnCallout;
        }
    }
}
