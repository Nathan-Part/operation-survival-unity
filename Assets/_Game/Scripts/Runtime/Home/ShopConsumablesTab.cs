using System.Linq;
using Game.Data;
using Game.Data.Rules;
using Game.Runtime.UI.Tactical;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Runtime
{
    /// Onglet Consommables : cliquer un article le montre en grand ; le bouton du bas en achète un de plus
    /// (web : achat direct, tous de rareté commune).
    public class ShopConsumablesTab
    {
        const float ViewFraction = 0.40f;

        readonly GameDatabase db;
        readonly MetaProgress meta;
        readonly ShopShowcase showcase;

        ScrollView grid;
        Label itemName, itemDetail;
        Button action;
        string selectedKey;

        public ShopConsumablesTab(GameDatabase database, MetaProgress metaProgress, ShopShowcase shopShowcase)
        {
            db = database;
            meta = metaProgress;
            showcase = shopShowcase;
        }

        public void Wire(VisualElement content)
        {
            if (content == null) return;
            grid = content.Q<ScrollView>("shop-consumables-grid");
            itemName = content.Q<Label>("shop-consumable-name");
            itemDetail = content.Q<Label>("shop-consumable-detail");
            action = content.Q<Button>("shop-consumable-action");
            ShopTiles.SetupWrap(grid);
            action.clicked += () =>
            {
                var item = System.Array.Find(db.consumables, c => c != null && c.key == selectedKey);
                if (item == null || meta?.Data == null) return;
                if (ShopRules.BuyConsumable(meta.Data, item.key, item.price)) { meta.Persist(); Changed?.Invoke(); }
            };
        }

        /// Achat : la boutique redessine aussi les crédits.
        public event System.Action Changed;

        public void Render()
        {
            var save = meta?.Data;
            if (save == null || grid == null) return;
            grid.Clear();

            var items = db.consumables.Where(c => c != null).ToList();
            if (items.Count == 0) return;
            var selected = items.Find(c => c.key == selectedKey) ?? items[0];
            selectedKey = selected.key;

            int Stock(ConsumableData c) => save.consumables.TryGetValue(c.key, out int n) ? n : 0;

            ShopTiles.AddRarityHeader(grid, Rarity.Common);
            foreach (var item in items)
            {
                var captured = item.key;
                grid.Add(ShopTiles.Build(new ShopTiles.Cell
                {
                    Icon = item.icon, Rarity = Rarity.Common,
                    Fallback = item.iconName == "heart" ? TacticalIconType.Plus : TacticalIconType.Target,
                    Name = item.displayName, Detail = $"Possédé : {Stock(item)}",
                    Selected = item == selected, Owned = true,
                }, () => { selectedKey = captured; Render(); }));
            }

            itemName.text = selected.displayName.ToUpperInvariant();
            string touch = GadgetController.KeyLabel(selected.key);
            itemDetail.text = $"Possédé : {Stock(selected)}" + (touch != null ? $" · Touche {touch}" : "");
            ShopTiles.SetBuy(action, selected.price, save.money);
            showcase?.Show("consumable:" + selected.key, selected.modelPrefab, Quaternion.identity, ViewFraction);
        }
    }
}
