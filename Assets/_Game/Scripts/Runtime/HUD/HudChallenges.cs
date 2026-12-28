using Game.Data.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// Défis (3 contrats quotidiens actifs, bas-gauche, parité hud.png) : barre de progression
    /// + libellé par contrat, lus chaque frame depuis `MetaProgress.Data.daily` (contrats déjà
    /// tirés/avancés par RunTracker/DailyContractRules, Phase 4 Lot 6 — ce widget ne fait
    /// qu'afficher, aucune nouvelle logique de calcul).
    /// Playtest Phase 5.1 (2026-07-09) : widget manquant, seuls succès/contrats en toast (HudToasts)
    /// existaient — pas de suivi de progression visible en continu pendant la partie.
    public class HudChallenges : MonoBehaviour
    {
        const int MaxRows = 3;

        MetaProgress meta;
        RectTransform[] fills;
        Text[] labels;

        public void Init(RectTransform root, MetaProgress metaProgress)
        {
            meta = metaProgress;

            // Parité hud2.png (point 12) : label « DÉFIS » + cartouches sombres empilés au-dessus
            // de la barre de vie (bas-gauche), fine progression violette en pied de cartouche.
            const float barWidth = 268f, barHeight = 40f, gap = 4f;
            float startY = 150f; // au-dessus de la vie (y=112..134)

            var title = HudBuild.MakeText(root, "DÉFIS", 17, TextAnchor.LowerLeft, "ChallengesTitle");
            var titleRect = title.rectTransform;
            titleRect.anchorMin = titleRect.anchorMax = titleRect.pivot = new Vector2(0f, 0f);
            titleRect.anchoredPosition = new Vector2(22f, startY + MaxRows * (barHeight + gap) + 2f);
            titleRect.sizeDelta = new Vector2(200f, 22f);
            title.color = HudBuild.Muted;

            fills = new RectTransform[MaxRows];
            labels = new Text[MaxRows];
            for (int i = 0; i < MaxRows; i++)
            {
                var back = HudBuild.MakeCartouche(root, $"ChallengeBack_{i}",
                    new Vector2(0f, 0f), new Vector2(0f, 0f),
                    new Vector2(22f, startY + i * (barHeight + gap)), new Vector2(barWidth, barHeight));
                back.sprite = null; // web : bandeau translucide à filet violet, sans biseau
                back.color = new Color(0.10f, 0.11f, 0.13f, 0.80f);
                var br = back.rectTransform;
                var side = HudBuild.MakeImage(br, HudBuild.Violet, $"ChallengeSide_{i}");
                side.rectTransform.anchorMin = Vector2.zero;
                side.rectTransform.anchorMax = new Vector2(0f, 1f);
                side.rectTransform.pivot = new Vector2(0f, 0.5f);
                side.rectTransform.sizeDelta = new Vector2(3f, 0f);

                var fill = HudBuild.MakeImage(br, HudBuild.Violet, $"ChallengeFill_{i}");
                fill.rectTransform.anchorMin = Vector2.zero;
                fill.rectTransform.anchorMax = new Vector2(0f, 0.07f); // fine barre en pied, x piloté par Update
                fill.rectTransform.sizeDelta = Vector2.zero;
                fill.rectTransform.pivot = new Vector2(0f, 0f);
                fills[i] = fill.rectTransform;

                var text = HudBuild.MakeText(br, "", 17, TextAnchor.MiddleLeft, $"ChallengeLabel_{i}");
                var tr = text.rectTransform;
                tr.anchorMin = Vector2.zero;
                tr.anchorMax = Vector2.one;
                tr.sizeDelta = new Vector2(-24f, 0f);
                tr.anchoredPosition = new Vector2(4f, 0f);
                labels[i] = text;

                back.gameObject.SetActive(false);
            }
        }

        void Update()
        {
            if (meta?.Data == null) return;
            var db = GameContext.Instance != null ? GameContext.Instance.database : null;
            var contracts = meta.Data.daily.contracts;

            for (int i = 0; i < MaxRows; i++)
            {
                bool has = i < contracts.Count;
                fills[i].transform.parent.gameObject.SetActive(has);
                if (!has) continue;

                var sc = contracts[i];
                var def = db != null ? FindContract(db.contracts, sc.id) : null;
                int target = def != null ? def.target : Mathf.Max(sc.progress, 1);
                string desc = def != null ? def.desc : sc.id;

                float frac = target > 0 ? Mathf.Clamp01((float)sc.progress / target) : (sc.done ? 1f : 0f);
                fills[i].anchorMax = new Vector2(frac, 0.07f); // fine barre en pied de cartouche (hud2.png)
                labels[i].text = sc.done ? $"<color=#4ade80>{desc.ToUpperInvariant()}</color>" : $"{desc.ToUpperInvariant()}  <color=#8a90a0>{sc.progress}/{target}</color>";
            }
        }

        static Game.Data.ContractData FindContract(Game.Data.ContractData[] pool, string id)
        {
            if (pool == null) return null;
            foreach (var c in pool) if (c != null && c.id == id) return c;
            return null;
        }
    }
}
