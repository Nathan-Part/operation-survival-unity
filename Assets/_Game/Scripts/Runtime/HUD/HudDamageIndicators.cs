using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// Indicateurs directionnels de dégâts (web #63) : 4 secteurs au bord de l'écran,
    /// fondu ~1 s après chaque coup reçu.
    public class HudDamageIndicators : MonoBehaviour
    {
        const float FadePerSecond = 1f;
        static readonly Color IndicatorColor = new Color(0.9f, 0.15f, 0.15f, 1f);

        PlayerHealth health;
        Transform playerBody;
        Camera cam;
        Image[] sectors; // 0 haut (devant), 1 droite, 2 bas (derrière), 3 gauche
        readonly float[] alpha = new float[4];

        public void Init(RectTransform root, PlayerHealth health, Transform playerBody, Camera camera)
        {
            this.health = health;
            this.playerBody = playerBody;
            cam = camera;
            sectors = new Image[4];
            // Halo rouge collé au bord de l'écran, du côté d'où vient le tir.
            var anchors = new[] { new Vector2(0.5f, 1f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0f), new Vector2(0f, 0.5f) };
            for (int i = 0; i < 4; i++)
            {
                var img = HudBuild.MakeImage(root, IndicatorColor, "DamageDir" + i);
                img.sprite = Glow();
                var rect = img.rectTransform;
                rect.anchorMin = rect.anchorMax = anchors[i];
                rect.pivot = new Vector2(0.5f, 1f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = new Vector2(i % 2 == 0 ? 1100f : 800f, 120f);
                rect.localRotation = Quaternion.Euler(0f, 0f, -90f * i);
                img.gameObject.SetActive(false);
                sectors[i] = img;
            }
            health.DamagedFrom += OnDamagedFrom;
        }

        static Sprite glow;

        static Sprite Glow()
        {
            if (glow != null) return glow;
            const int w = 64, h = 32;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float side = (x + 0.5f) / w * 2f - 1f, depth = 1f - (y + 0.5f) / h; // 0 = bord de l'écran
                    float a = Mathf.Clamp01(1f - side * side - depth);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            tex.Apply();
            return glow = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }

        void OnDamagedFrom(float amount, Vector3 sourcePos)
        {
            if (playerBody == null || cam == null) return;
            float worldAngle = DamageIndicatorModel.WorldAngleDeg(playerBody.position, sourcePos);
            int sector = DamageIndicatorModel.SectorFor(worldAngle, cam.transform.eulerAngles.y);
            alpha[sector] = 1f;
        }

        void Update()
        {
            for (int i = 0; i < 4; i++)
            {
                if (alpha[i] <= 0f)
                {
                    if (sectors[i].gameObject.activeSelf) sectors[i].gameObject.SetActive(false);
                    continue;
                }
                alpha[i] = Mathf.Max(0f, alpha[i] - FadePerSecond * Time.deltaTime);
                var c = IndicatorColor;
                c.a = alpha[i];
                sectors[i].color = c;
                if (!sectors[i].gameObject.activeSelf) sectors[i].gameObject.SetActive(true);
            }
        }

        void OnDestroy()
        {
            if (health != null) health.DamagedFrom -= OnDamagedFrom;
        }
    }
}
