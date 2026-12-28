using System;
using Game.Data;
using Game.Runtime.UI.Tactical;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Runtime
{
    /// Briques communes aux grilles de la boutique (Accessoires, Boost, Consommables) : en-tête de rareté
    /// et cellule entièrement cliquable (vignette ronde + nom + détail).
    public static class ShopTiles
    {
        public static void SetupWrap(ScrollView scroll)
        {
            if (scroll == null) return;
            scroll.contentContainer.style.flexDirection = FlexDirection.Row;
            scroll.contentContainer.style.flexWrap = Wrap.Wrap;
        }

        public static void AddRarityHeader(ScrollView grid, Rarity rarity)
        {
            var row = new VisualElement();
            row.AddToClassList("rarity-header-row");
            var color = RarityColor(rarity);
            var label = new Label(RarityName(rarity).ToUpperInvariant());
            label.AddToClassList("rarity-header-label");
            label.style.color = color;
            label.style.borderTopColor = label.style.borderBottomColor = color;
            label.style.borderLeftColor = label.style.borderRightColor = color;
            row.Add(label);
            var line = new VisualElement();
            line.AddToClassList("rarity-header-line");
            line.style.backgroundColor = color;
            row.Add(line);
            grid.Add(row);
        }

        public struct Cell
        {
            public Sprite Icon;
            public TacticalIconType Fallback;
            public Rarity Rarity;
            public string Name, Detail;
            public bool Selected, Owned, Equipped;
        }

        /// Toute la cellule réagit au clic : l'image, le nom et le détail.
        public static VisualElement Build(Cell cell, Action clicked)
        {
            var tile = new VisualElement();
            tile.AddToClassList("gridcell");
            tile.EnableInClassList("selected", cell.Selected);
            tile.AddManipulator(new Clickable(clicked));

            var circle = new VisualElement { pickingMode = PickingMode.Ignore };
            circle.AddToClassList("acctile");
            circle.AddToClassList("acc-round");
            circle.AddToClassList(RarityClass("rar-", cell.Rarity));
            circle.EnableInClassList("active", cell.Selected);
            circle.EnableInClassList("owned", cell.Owned);
            if (cell.Icon != null)
            {
                var image = new Image { sprite = cell.Icon };
                image.AddToClassList("acctile-img");
                circle.Add(image);
            }
            else circle.Add(TacticalIcon.Create(cell.Fallback, RarityColor(cell.Rarity), 48f));

            if (cell.Equipped)
            {
                var check = new Label("✓");
                check.AddToClassList("acc-check");
                circle.Add(check);
            }
            else if (!cell.Owned)
            {
                var badge = new VisualElement();
                badge.AddToClassList("acc-lock");
                badge.Add(TacticalIcon.Create(TacticalIconType.Lock, Color.white, 13f));
                circle.Add(badge);
            }
            tile.Add(circle);

            var name = new Label(cell.Name) { pickingMode = PickingMode.Ignore };
            name.AddToClassList("gridcell-name");
            tile.Add(name);
            if (!string.IsNullOrEmpty(cell.Detail))
            {
                var detail = new Label(cell.Detail) { pickingMode = PickingMode.Ignore };
                detail.AddToClassList("gridcell-stat");
                tile.Add(detail);
            }
            return tile;
        }

        /// Bouton d'achat : dit combien il manque au lieu de rester grisé sans explication.
        public static void SetBuy(Button button, int price, int money)
        {
            bool affordable = money >= price;
            button.text = affordable ? $"ACHETER · {price} CR" : $"{price} CR · IL TE MANQUE {price - money} CR";
            button.EnableInClassList("buy", true);
            button.SetEnabled(affordable);
        }

        public static string RarityClass(string prefix, Rarity r) => prefix + r switch
        {
            Rarity.Rare => "rare",
            Rarity.Epic => "epic",
            Rarity.Legendary => "legendary",
            _ => "common",
        };

        // web: RARITIES (main.js:82-87)
        public static string RarityName(Rarity r) => r switch
        {
            Rarity.Rare => "Rare",
            Rarity.Epic => "Épique",
            Rarity.Legendary => "Légendaire",
            _ => "Commun",
        };

        public static Color RarityColor(Rarity r) => r switch
        {
            Rarity.Rare => new Color(0.310f, 0.616f, 1f),
            Rarity.Epic => new Color(0.690f, 0.400f, 1f),
            Rarity.Legendary => new Color(1f, 0.690f, 0.180f),
            _ => new Color(0.604f, 0.639f, 0.698f),
        };
    }
}
