using Game.Data;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// Kill feed (web #54) : liste haut droite, couleur = radarColor de l'ennemi.
    public class HudKillFeed : MonoBehaviour
    {
        readonly KillFeedModel model = new KillFeedModel();
        Text[] lines;
        Image[] sides, backs;

        public void Init(RectTransform root, WeaponController weapon)
        {
            lines = new Text[KillFeedModel.MaxEntries];
            sides = new Image[lines.Length];
            backs = new Image[lines.Length];
            for (int i = 0; i < lines.Length; i++)
            {
                var back = HudBuild.MakeImage(root, new Color(0.03f, 0.035f, 0.05f, 0.72f), "KillFeedLine");
                var rect = back.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
                rect.anchoredPosition = new Vector2(-10f, -236f - i * 36f); // sous le radar
                backs[i] = back;
                var side = HudBuild.MakeImage(rect, Color.white, "Side");
                side.rectTransform.anchorMin = Vector2.zero;
                side.rectTransform.anchorMax = new Vector2(0f, 1f);
                side.rectTransform.pivot = new Vector2(0f, 0.5f);
                side.rectTransform.sizeDelta = new Vector2(4f, 0f);
                sides[i] = side;
                var line = HudBuild.MakeText(rect, "", 20, TextAnchor.MiddleRight, "Label");
                line.rectTransform.anchorMin = Vector2.zero;
                line.rectTransform.anchorMax = Vector2.one;
                line.rectTransform.offsetMin = Vector2.zero;
                line.rectTransform.offsetMax = new Vector2(-12f, 0f);
                lines[i] = line;
                back.gameObject.SetActive(false);
            }
            weapon.HitConfirmed += OnHit;
        }

        void OnHit(HitZone zone, bool killed, EnemyHealth target)
        {
            if (!killed || target == null || target.Data == null) return;
            var data = target.Data;
            model.Push(data.displayName, zone == HitZone.Head, data.id == "boss", EnemySpawner.RadarColor(data));
        }

        void Update()
        {
            model.Tick(Time.deltaTime);
            for (int i = 0; i < lines.Length; i++)
            {
                bool show = i < model.Entries.Count;
                if (backs[i].gameObject.activeSelf != show) backs[i].gameObject.SetActive(show);
                if (!show) continue;
                var entry = model.Entries[i];
                float alpha = KillFeedModel.Alpha(entry.age);
                lines[i].text = entry.text.ToUpperInvariant();
                lines[i].color = new Color(1f, 1f, 1f, alpha);
                backs[i].color = new Color(0.03f, 0.035f, 0.05f, 0.72f * alpha);
                sides[i].color = new Color(entry.color.r, entry.color.g, entry.color.b, alpha);
                backs[i].rectTransform.sizeDelta = new Vector2(lines[i].preferredWidth + 30f, 32f);
            }
        }
    }
}
