using Game.Data.Save;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Runtime
{
    /// Stocks des 11 consommables (haut-gauche, parité web hud.png) : une ligne icone+quantite par
    /// consommable, lue chaque frame depuis le save persistant (cout nul, valeurs rares).
    /// Playtest Phase 5.1 (2026-07-09) : remplace l'ancienne ligne unique "B:14  N:8  H:5 ..." (relevee
    /// par Nathan comme un libelle de debug, cf. bug-entity.png) par des lignes lisibles empilees.
    public class HudConsumables : MonoBehaviour
    {
        // Noms courts et pas des glyphes emoji : LegacyRuntime.ttf (police uGUI du HUD) ne contient
        // pas les emojis — ils rendaient en cases vides, ne laissant que des nombres nus a l'ecran
        // (constate sur capture, playtest 2026-07-10). Les vraies icones viendront avec les sprites.
        static readonly (string key, string glyph, string label)[] Slots =
        {
            ("frag", "Grenade", "B"), ("flashbang", "Flash", "N"), ("smoke", "Fumigène", "H"), ("sticky", "Collante", "J"),
            ("molotov", "Molotov", "K"), ("emp", "EMP", "O"), ("medkit", "Medkit", "Z"),
            ("energy-cell", "Cellule", "7"), ("repair-drone", "Drone", "8"), ("scanner", "Scanner", "9"), ("teleport-beacon", "Balise", "0")
        };

        MetaProgress meta;
        ConsumableThrower thrower; // conservé pour usage futur (ex: griser un slot sans stock)
        Text[] rows;
        bool[] hasIcon;

        public void Init(RectTransform root, MetaProgress meta, ConsumableThrower thrower)
        {
            this.meta = meta;
            this.thrower = thrower;

            // Parité hud.png : colonne de petits cartouches « icône + quantité » (nom si pas d'icône).
            const float rowHeight = 41f, gap = 5f, startY = -62f;
            var db = GameContext.Instance != null ? GameContext.Instance.database : null;
            rows = new Text[Slots.Length];
            hasIcon = new bool[Slots.Length];
            for (int i = 0; i < Slots.Length; i++)
            {
                Sprite icon = null;
                if (db != null)
                    foreach (var c in db.consumables)
                        if (c != null && c.key == Slots[i].key) icon = c.icon;
                hasIcon[i] = icon != null;

                var cartouche = HudBuild.MakeCartouche(root, $"Consumable_{Slots[i].key}",
                    new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(22f, startY - i * (rowHeight + gap)), new Vector2(icon != null ? 78f : 104f, rowHeight));
                if (icon != null)
                {
                    var img = HudBuild.MakeImage(cartouche.rectTransform, Color.white, "Icon");
                    img.sprite = icon;
                    img.preserveAspect = true;
                    img.rectTransform.anchorMin = img.rectTransform.anchorMax = img.rectTransform.pivot = new Vector2(0f, 0.5f);
                    img.rectTransform.anchoredPosition = new Vector2(8f, 0f);
                    img.rectTransform.sizeDelta = new Vector2(30f, 30f);
                }
                var text = HudBuild.MakeText(cartouche.rectTransform, "", 20, TextAnchor.MiddleLeft, "Label");
                var r = text.rectTransform;
                r.anchorMin = Vector2.zero;
                r.anchorMax = Vector2.one;
                r.offsetMin = new Vector2(icon != null ? 44f : 14f, 0f);
                r.offsetMax = Vector2.zero;
                text.color = HudBuild.Muted;
                rows[i] = text;
            }
        }

        void Update()
        {
            if (meta?.Data == null) return;
            for (int i = 0; i < Slots.Length; i++)
            {
                meta.Data.consumables.TryGetValue(Slots[i].key, out int n);
                rows[i].text = hasIcon[i] ? n.ToString() : $"{Slots[i].glyph.ToUpperInvariant()} {n}";
            }
        }
    }
}
