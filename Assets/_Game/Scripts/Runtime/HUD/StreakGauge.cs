using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    public enum StreakState { Charging, Ready, NextWave }

    /// Jauge d'une série de points : icône dans un anneau qui se remplit, partagée par le HUD du PC et les boutons du téléphone.
    /// Elle a son propre Canvas : son mouvement ne fait pas redessiner le reste de l'écran.
    public class StreakGauge
    {
        const float BumpSeconds = 0.25f, PopSeconds = 0.45f, BreathPeriod = 2.4f;
        static readonly Color Grey = new Color(0.62f, 0.65f, 0.72f), RingReady = new Color(0.66f, 0.5f, 1f);
        static int soundFrame = -1; // deux séries prêtes sur la même élimination : un seul son

        readonly string key;
        readonly Image ring, icon, flash, sandglass;
        float fill = -1f, bumpAt = -10f, popAt = -10f;
        bool still;

        public RectTransform Root { get; }
        /// Taille affichée, par rapport à la construction.
        public float Scale { get => scale; set { if (scale == value) return; scale = value; still = false; } }
        float scale = 1f;
        public StreakState State { get; private set; }
        public float Shown => ring.fillAmount;
        /// Nombre de passages à « prêt » : un son chacun.
        public int ReadyMoments { get; private set; }

        public static StreakState StateOf(LoadoutModel model, string key) =>
            model.IsLocked(key) ? StreakState.NextWave : model.IsReady(key) ? StreakState.Ready : StreakState.Charging;

        public StreakGauge(RectTransform parent, string key, float size, LoadoutModel model)
        {
            this.key = key;
            Root = HudBuild.MakeCentered(parent, "StreakGauge_" + key);
            Root.gameObject.AddComponent<Canvas>();
            Root.sizeDelta = new Vector2(size, size);
            Layer("Back", HudBuild.CircleSprite(), new Color(0.07f, 0.078f, 0.105f, 0.72f), 1f); // lisible sur sol blanc comme sur sol noir
            Layer("Track", RingSprite(), new Color(1f, 1f, 1f, 0.22f), 1f);
            ring = Layer("Ring", RingSprite(), Grey, 1f);
            ring.type = Image.Type.Filled; ring.fillMethod = Image.FillMethod.Radial360; ring.fillOrigin = (int)Image.Origin360.Top; ring.fillClockwise = true;
            icon = Layer("Icon", Icon(key), Grey, 0.68f);
            icon.preserveAspect = true; icon.enabled = icon.sprite != null;
            sandglass = Layer("Sandglass", SandglassSprite(), Color.white, 0.42f);
            sandglass.rectTransform.anchoredPosition = new Vector2(size * 0.36f, -size * 0.36f);
            flash = Layer("Flash", HudBuild.CircleSprite(), Color.clear, 1f);
            flash.enabled = false;
            State = StateOf(model, key);
            Paint();
            Fill(model.Fill(key));
        }

        Image Layer(string name, Sprite sprite, Color color, float scale)
        {
            var image = HudBuild.MakeImage(Root, color, name);
            image.sprite = sprite;
            image.rectTransform.sizeDelta = Root.sizeDelta * scale;
            return image;
        }

        /// À appeler tant que la jauge est affichée. Vrai à l'image où la série devient prête.
        public bool Tick(LoadoutModel model)
        {
            var state = StateOf(model, key);
            bool justReady = state == StreakState.Ready && State != StreakState.Ready;
            if (state != State) { State = state; Paint(); }
            float now = model.Fill(key);
            if (now > fill && !justReady) bumpAt = Time.time;
            if (now != fill) Fill(now);
            if (justReady)
            {
                popAt = Time.time; ReadyMoments++;
                if (soundFrame != Time.frameCount) { soundFrame = Time.frameCount; AudioKit.Instance?.Play("streakReady"); }
            }
            Animate();
            return justReady;
        }

        void Fill(float value) { fill = value; ring.fillAmount = value; }

        void Paint()
        {
            bool ready = State == StreakState.Ready;
            ring.color = ready ? RingReady : Grey;
            icon.color = ready ? Color.white : State == StreakState.NextWave ? new Color(Grey.r, Grey.g, Grey.b, 0.45f) : Grey;
            sandglass.enabled = State == StreakState.NextWave;
        }

        /// Élimination : petit rebond. Prête : l'icône grossit une fois avec un éclat blanc qui s'efface, puis respire doucement.
        void Animate()
        {
            float bump = (Time.time - bumpAt) / BumpSeconds, pop = (Time.time - popAt) / PopSeconds;
            bool ready = State == StreakState.Ready;
            if (still && !ready && bump >= 1f && pop >= 1f) return; // au repos : rien ne bouge, rien n'est redessiné
            still = !ready && bump >= 1f && pop >= 1f;
            float gauge = scale * (bump < 1f ? 1f + 0.12f * Mathf.Sin(bump * Mathf.PI) : 1f);
            float inner = !ready ? 1f : pop < 1f ? 1f + 0.4f * Mathf.Sin(pop * Mathf.PI) : 1f + 0.03f * (1f - Mathf.Cos((Time.time - popAt - PopSeconds) * 2f * Mathf.PI / BreathPeriod));
            Root.localScale = new Vector3(gauge, gauge, 1f);
            icon.rectTransform.localScale = new Vector3(inner, inner, 1f);
            flash.enabled = pop < 1f;
            if (flash.enabled) flash.color = new Color(1f, 1f, 1f, 0.85f * (1f - pop) * (1f - pop));
        }

        public static Sprite Icon(string key) => Resources.Load<Sprite>("Streaks/" + key);

        static Sprite ringSprite, sandglassSprite;

        static Sprite RingSprite()
        {
            if (ringSprite == null) ringSprite = Draw((x, y) => { float d = Mathf.Sqrt(x * x + y * y); return Mathf.Min(1f - d, d - 0.84f); });
            return ringSprite;
        }

        static Sprite SandglassSprite()
        {
            if (sandglassSprite == null) sandglassSprite = Draw((x, y) =>
            {
                float bulbs = Mathf.Min(0.12f + Mathf.Abs(y) * 0.62f - Mathf.Abs(x), 0.8f - Mathf.Abs(y));
                float caps = Mathf.Min(0.68f - Mathf.Abs(x), 0.12f - Mathf.Abs(Mathf.Abs(y) - 0.84f));
                return Mathf.Max(bulbs, caps);
            });
            return sandglassSprite;
        }

        /// Forme blanche lissée ; inside : distance au bord, positive dedans, dans un carré de -1 à 1.
        static Sprite Draw(System.Func<float, float, float> inside)
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.ARGB32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(inside((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f) * size * 0.5f + 0.5f)));
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }
    }
}
