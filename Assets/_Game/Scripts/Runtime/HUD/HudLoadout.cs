using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// Jauges de la série de points loadout (web #156) : une par bonus sélectionné,
    /// touche + libellé + remplissage, « PRÊT » affiché quand la jauge est pleine.
    public class HudLoadout : MonoBehaviour
    {
        static readonly (string key, string label, string keyLabel)[] AllSlots =
        {
            ("turret", "Tourelle", "L"), ("mine", "Mine", "Y"), ("airstrike", "Frappe aérienne", "U"),
            ("carepackage", "Colis", "I"), ("dog", "Chien", "4"), ("raptor", "Raptor", "5"),
            ("exosuit", "Exosuit", "6"),
        };

        LoadoutController loadout;
        RectTransform[] fills;
        Text[] labels;
        string[] keys;
        string[] displayLabels;

        // Playtest Phase 5.1 (2026-07-09) : jauges deplacees bas-droite (parite hud.png, au-dessus de
        // "ennemis restants"/munitions) — l'ancien affichage "L Tourelle"/"Y Mine" en bas-gauche etait
        // releve comme un libelle de debug par Nathan. Le libelle garde juste le nom du bonus (la
        // touche assignee n'est plus prefixee dans le texte, deja visible dans le manuel Comment jouer).
        public void Init(RectTransform root, LoadoutController loadout)
        {
            this.loadout = loadout;
            var selected = loadout.Model.Selected;
            fills = new RectTransform[selected.Count];
            labels = new Text[selected.Count];
            keys = new string[selected.Count];
            displayLabels = new string[selected.Count];

            // Parité hud2.png (point 12) : par jauge, ligne « NOM DU BONUS …… TOUCHE » au-dessus
            // d'une barre violette fine — empilées bas-droite au-dessus du bandeau rouge ennemis.
            const float barWidth = 268f, barHeight = 8f, rowGap = 48f;
            float startY = 172f;
            for (int i = 0; i < selected.Count; i++)
            {
                string key = selected[i];
                keys[i] = key;
                string label = key;
                string keyLabel = "";
                foreach (var s in AllSlots) if (s.key == key) { label = s.label; keyLabel = s.keyLabel; break; }
                displayLabels[i] = label.ToUpperInvariant();

                float y = startY + i * rowGap;

                var back = HudBuild.MakeImage(root, HudBuild.Track, $"LoadoutBack_{key}");
                var br = back.rectTransform;
                br.anchorMin = br.anchorMax = br.pivot = new Vector2(1f, 0f);
                br.anchoredPosition = new Vector2(-10f, y);
                br.sizeDelta = new Vector2(barWidth, barHeight);

                var f = HudBuild.MakeImage(back.rectTransform, HudBuild.Violet, $"LoadoutFill_{key}");
                f.rectTransform.anchorMin = Vector2.zero;
                f.rectTransform.anchorMax = Vector2.one;
                f.rectTransform.sizeDelta = Vector2.zero;
                f.rectTransform.pivot = new Vector2(0f, 0.5f);
                fills[i] = f.rectTransform;

                var text = HudBuild.MakeText(root, displayLabels[i], 17, TextAnchor.LowerLeft, $"LoadoutLabel_{key}");
                var tr = text.rectTransform;
                tr.anchorMin = tr.anchorMax = tr.pivot = new Vector2(1f, 0f);
                tr.anchoredPosition = new Vector2(-10f, y + barHeight + 2f);
                tr.sizeDelta = new Vector2(barWidth, 22f);
                labels[i] = text;

                var keyText = HudBuild.MakeText(root, keyLabel, 17, TextAnchor.LowerRight, $"LoadoutKey_{key}");
                var kr = keyText.rectTransform;
                kr.anchorMin = kr.anchorMax = kr.pivot = new Vector2(1f, 0f);
                kr.anchoredPosition = new Vector2(-10f, y + barHeight + 2f);
                kr.sizeDelta = new Vector2(barWidth, 22f);
                keyText.color = HudBuild.Muted;
            }
        }

        void Update()
        {
            if (loadout?.Model == null) return;
            for (int i = 0; i < keys.Length; i++)
            {
                string key = keys[i];
                fills[i].anchorMax = new Vector2(loadout.Model.Fill(key), 1f);
                bool ready = loadout.Model.IsReady(key);
                bool waiting = loadout.Model.IsLocked(key) && loadout.Model.Fill(key) >= 1f;
                labels[i].text = ready ? $"{displayLabels[i]} — PRÊT" : waiting ? $"{displayLabels[i]} — VAGUE SUIVANTE" : displayLabels[i];
            }
        }
    }
}
