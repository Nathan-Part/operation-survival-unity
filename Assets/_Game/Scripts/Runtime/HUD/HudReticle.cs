using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// Réticule ↔ viseur (sight) en visée ↔ lunette sniper plein écran (web #61) :
    /// crosshair masqué quand on vise, sight 4 traits + point, overlay scope assombri.
    public class HudReticle : MonoBehaviour
    {
        PlayerViewController view;
        GameObject crosshair;
        GameObject sight;
        GameObject scopeOverlay;

        public void Init(RectTransform root, PlayerViewController view, GameObject existingCrosshair)
        {
            this.view = view;
            crosshair = existingCrosshair;

            // Sight : 4 traits fins autour du centre + point central
            var sightRect = HudBuild.MakeCentered(root, "Sight");
            var offsets = new Vector2[] { new Vector2(0f, 22f), new Vector2(22f, 0f), new Vector2(0f, -22f), new Vector2(-22f, 0f) };
            for (int i = 0; i < 4; i++)
            {
                var stroke = HudBuild.MakeImage(sightRect, new Color(1f, 1f, 1f, 0.9f), "SightStroke");
                stroke.rectTransform.sizeDelta = i % 2 == 0 ? new Vector2(2f, 12f) : new Vector2(12f, 2f);
                stroke.rectTransform.anchoredPosition = offsets[i];
            }
            var dot = HudBuild.MakeImage(sightRect, new Color(1f, 1f, 1f, 0.9f), "SightDot");
            dot.rectTransform.sizeDelta = new Vector2(3f, 3f);
            sight = sightRect.gameObject;
            sight.SetActive(false);

            // Lunette : disque à bord flou sur toute la hauteur, noir autour, réticule gradué
            var scopeRect = HudBuild.Fullscreen(root, "ScopeOverlay");
            var lens = new GameObject("ScopeLens", typeof(RectTransform)).AddComponent<RawImage>();
            lens.raycastTarget = false;
            lens.texture = ScopeTexture();
            var lensRect = lens.rectTransform;
            lensRect.SetParent(scopeRect, false);
            var fitter = lens.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = 1f;
            const float far = 4000f, overlap = 2f;
            for (int i = 0; i < 4; i++)
            {
                bool horizontal = i < 2, positive = i % 2 == 0;
                float edge = positive ? 1f : 0f;
                var side = HudBuild.MakeImage(lensRect, Color.black, "ScopeSide").rectTransform;
                side.anchorMin = horizontal ? new Vector2(edge, 0f) : new Vector2(0f, edge);
                side.anchorMax = horizontal ? new Vector2(edge, 1f) : new Vector2(1f, edge);
                side.pivot = horizontal ? new Vector2(1f - edge, 0.5f) : new Vector2(0.5f, 1f - edge);
                side.sizeDelta = new Vector2(far, far);
                side.anchoredPosition = (horizontal ? Vector2.left : Vector2.down) * (positive ? overlap : -overlap);
            }
            MakeScopeReticle(lensRect);
            scopeOverlay = scopeRect.gameObject;
            scopeOverlay.SetActive(false);
        }

        static void MakeScopeReticle(RectTransform lens)
        {
            var ink = new Color(0f, 0f, 0f, 0.9f);
            void Bar(Vector2 position, Vector2 size, Color color)
            {
                var r = HudBuild.MakeImage(lens, color, "ScopeMark").rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
                r.anchoredPosition = position;
                r.sizeDelta = size;
            }
            for (int axis = 0; axis < 2; axis++)
            {
                Vector2 Along(float a, float b) => axis == 0 ? new Vector2(a, b) : new Vector2(b, a);
                foreach (int side in new[] { -1, 1 })
                {
                    Bar(Along(side * 145f, 0f), Along(250f, 2f), ink);  // fil fin, ouvert au centre
                    Bar(Along(side * 400f, 0f), Along(260f, 9f), ink);  // branche épaisse
                    for (int i = 1; i <= 5; i++) Bar(Along(side * 45f * i, 0f), Along(2f, i == 5 ? 20f : 12f), ink);
                }
            }
            Bar(Vector2.zero, new Vector2(5f, 5f), new Color(1f, 0.16f, 0.1f, 1f));
        }

        static Texture2D scopeTexture;

        /// Noir percé d'un disque, ombre douce au bord.
        static Texture2D ScopeTexture()
        {
            if (scopeTexture != null) return scopeTexture;
            const int n = 512;
            scopeTexture = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float r = new Vector2((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f).magnitude;
                    float shade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.72f, 0.95f, r));
                    pixels[y * n + x] = new Color(0f, 0f, 0f, shade);
                }
            scopeTexture.SetPixels32(pixels);
            scopeTexture.Apply();
            return scopeTexture;
        }

        void Update()
        {
            if (view == null) return;
            bool aiming = view.AimHeld && !view.IsDead;
            bool scope = view.ScopeOn;
            if (crosshair != null && crosshair.activeSelf == aiming) crosshair.SetActive(!aiming); // web: crosshair masqué en visée
            bool drawn = aiming && !scope && !view.AimsThroughSight; // sinon c'est le viseur de l'arme qui sert
            if (sight.activeSelf != drawn) sight.SetActive(drawn);
            if (scopeOverlay.activeSelf != scope) scopeOverlay.SetActive(scope);
        }
    }
}
