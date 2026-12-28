using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// Liste des power-ups actifs (web #34+), en haut à gauche : id + temps restant, mise à jour live.
    public class HudPowerUps : MonoBehaviour
    {
        const int MaxLines = 6;

        PowerUpRuntime powerups;
        Text[] lines;
        readonly List<KeyValuePair<string, float>> buffer = new List<KeyValuePair<string, float>>();

        public void Init(RectTransform root, PowerUpRuntime powerups)
        {
            this.powerups = powerups;
            lines = new Text[MaxLines];
            for (int i = 0; i < MaxLines; i++)
            {
                var text = HudBuild.MakeText(root, "", 22, TextAnchor.MiddleCenter, $"PowerUpLine_{i}");
                var rect = text.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
                rect.pivot = new Vector2(0.5f, 0f);
                rect.anchoredPosition = new Vector2(0f, 134f + i * 26f); // au-dessus du bouclier
                rect.sizeDelta = new Vector2(360f, 24f);
                text.color = new Color(1f, 1f, 1f, 0.9f);
                text.gameObject.SetActive(false);
                lines[i] = text;
            }
        }

        /// Nom affiché de la fiche (« Slow-mo »), l'identifiant en secours.
        static string NameOf(string id)
        {
            var db = GameContext.Instance != null ? GameContext.Instance.database : null;
            if (db != null)
                foreach (var p in db.powerUps)
                    if (p != null && p.id == id) return p.displayName.ToUpperInvariant();
            return id;
        }

        void Update()
        {
            if (powerups == null) return;
            buffer.Clear();
            foreach (var kv in powerups.Active)
            {
                float remaining = kv.Value - Time.time;
                if (remaining > 0f) buffer.Add(new KeyValuePair<string, float>(kv.Key, remaining));
            }
            buffer.Sort((a, b) => b.Value.CompareTo(a.Value)); // plus longue durée restante en premier

            for (int i = 0; i < MaxLines; i++)
            {
                bool show = i < buffer.Count;
                if (lines[i].gameObject.activeSelf != show) lines[i].gameObject.SetActive(show);
                if (show) lines[i].text = $"{NameOf(buffer[i].Key)} <color=#8b5cf6>{buffer[i].Value:0.0} s</color>";
            }
        }
    }
}
