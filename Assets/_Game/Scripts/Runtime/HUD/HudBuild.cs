using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// Helpers de construction uGUI en code (D7), partagés par les composants HUD.
    public static class HudBuild
    {
        static Font uiFont;

        /// Barlow Condensed (police du HUD web) ; police intégrée en secours si le fichier manque.
        public static Font UiFont
        {
            get
            {
                if (uiFont == null) uiFont = Resources.Load<Font>("Fonts/HudFont");
                if (uiFont == null) uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return uiFont;
            }
        }

        public static readonly Color Violet = new Color(0.545f, 0.361f, 0.965f);   // #8b5cf6
        public static readonly Color Muted = new Color(0.82f, 0.84f, 0.90f);
        public static readonly Color Track = new Color(0.07f, 0.078f, 0.105f, 0.88f); // fond des jauges
        static readonly Color PanelFill = new Color(0.07f, 0.078f, 0.105f, 0.92f);
        static readonly Color PanelBorder = new Color(0.27f, 0.29f, 0.35f, 0.95f);


        public static Image MakeImage(RectTransform parent, Color color, string name = "Image")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static Text MakeText(RectTransform parent, string content, int size, TextAnchor anchor, string name = "Text")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = UiFont;
            text.fontSize = size;
            text.alignment = anchor;
            text.text = content;
            text.color = Color.white;
            text.raycastTarget = false;
            text.verticalOverflow = VerticalWrapMode.Overflow; // Barlow est haute : une boîte trop juste effaçait la ligne
            var shadow = go.AddComponent<Shadow>();            // lisible aussi sur le sol blanc d'Utopia
            shadow.effectColor = new Color(0f, 0f, 0f, 0.75f);
            shadow.effectDistance = new Vector2(1.2f, -1.2f);
            return text;
        }

        public static RectTransform MakeCentered(RectTransform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = Vector2.zero;
            return rect;
        }

        public static RectTransform Fullscreen(RectTransform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            return rect;
        }

        /// Cartouche sombre du HUD web (hud2.png) : rectangle très foncé semi-opaque.
        public static Image MakeCartouche(RectTransform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var img = MakeImage(parent, Color.white, name);
            Bevel(img, PanelFill, PanelBorder);
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = anchor;
            img.rectTransform.pivot = pivot;
            img.rectTransform.anchoredPosition = pos;
            img.rectTransform.sizeDelta = size;
            return img;
        }

        /// Séparateurs verticaux sombres régulièrement espacés (barre de vie segmentée, hud2.png).
        public static void MakeSegments(RectTransform bar, int count, float height)
        {
            for (int i = 1; i < count; i++)
            {
                var sep = MakeImage(bar, new Color(0.055f, 0.065f, 0.10f, 0.9f), $"Seg_{i}");
                sep.rectTransform.anchorMin = sep.rectTransform.anchorMax = new Vector2((float)i / count, 0.5f);
                sep.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                sep.rectTransform.anchoredPosition = Vector2.zero;
                sep.rectTransform.sizeDelta = new Vector2(2f, height);
            }
        }

        static readonly System.Collections.Generic.Dictionary<(Color, Color), Sprite> bevels =
            new System.Collections.Generic.Dictionary<(Color, Color), Sprite>();

        /// Donne à l'image le contour du HUD web : coin bas-droit coupé, liseré fin (sprite 9-slice généré).
        public static void Bevel(Image image, Color fill, Color border)
        {
            if (!bevels.TryGetValue((fill, border), out var sprite) || sprite == null)
            {
                const int size = 48, cut = 14, line = 2;
                var tex = new Texture2D(size, size, TextureFormat.ARGB32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float edge = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                        float corner = ((size - 1 - x) + y - cut) / 1.41421f; // distance à la coupe bas-droite
                        float d = Mathf.Min(edge + 1f, corner + 0.5f);
                        var c = d <= line ? border : fill;
                        c.a *= Mathf.Clamp01(d);
                        tex.SetPixel(x, y, c);
                    }
                tex.Apply();
                sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.one * 18f);
                bevels[(fill, border)] = sprite;
            }
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
        }

        static Sprite slantSprite;

        /// Parallélogramme (bandeau rouge « N ENNEMIS » du web).
        public static Sprite SlantSprite()
        {
            if (slantSprite != null) return slantSprite;
            const int w = 96, h = 32, slant = 9;
            var tex = new Texture2D(w, h, TextureFormat.ARGB32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float left = slant * (float)y / (h - 1), right = w - 1 - slant * (1f - (float)y / (h - 1));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Min(x - left, right - x) + 1f)));
                }
            tex.Apply();
            slantSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(12f, 0f, 12f, 0f));
            return slantSprite;
        }

        static Sprite cachedCircleSprite;

        /// Disque plein antialiasé (minimap ronde, pastilles) — généré une fois, partagé.
        public static Sprite CircleSprite()
        {
            if (cachedCircleSprite != null) return cachedCircleSprite;
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.ARGB32, false);
            float r = size / 2f;
            var center = new Vector2(r, r);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(r - d)));
                }
            tex.Apply();
            cachedCircleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            return cachedCircleSprite;
        }
    }
}
