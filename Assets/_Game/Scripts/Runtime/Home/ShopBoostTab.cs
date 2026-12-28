using System.Linq;
using Game.Data;
using Game.Data.Rules;
using Game.Runtime.UI.Tactical;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Runtime
{
    /// Onglet Boost : cliquer un article le montre en grand dans la vitrine 3D ; le bouton du bas l'achète,
    /// l'équipe ou le retire (web renderBoost/equipBoost : un boost par emplacement).
    public class ShopBoostTab
    {
        const float ViewFraction = 0.42f;

        readonly GameDatabase db;
        readonly MetaProgress meta;
        readonly ShopShowcase showcase;

        ScrollView grid;
        Label itemName, itemDetail;
        Button action;
        string selectedId;

        public ShopBoostTab(GameDatabase database, MetaProgress metaProgress, ShopShowcase shopShowcase)
        {
            db = database;
            meta = metaProgress;
            showcase = shopShowcase;
        }

        public void Wire(VisualElement content)
        {
            if (content == null) return;
            grid = content.Q<ScrollView>("shop-boost-grid");
            itemName = content.Q<Label>("shop-boost-name");
            itemDetail = content.Q<Label>("shop-boost-detail");
            action = content.Q<Button>("shop-boost-action");
            ShopTiles.SetupWrap(grid);
            action.clicked += Act;
        }

        static string SlotKey(BoostData b) => b.slot.ToString().ToLowerInvariant();

        bool IsEquipped(BoostData b) =>
            meta.Data.ownedBoosts.Contains(b.id) && meta.Data.equippedBoosts.TryGetValue(SlotKey(b), out string id) && id == b.id;

        void Act()
        {
            var boost = System.Array.Find(db.boosts, b => b != null && b.id == selectedId);
            if (boost == null || meta?.Data == null) return;
            bool changed = meta.Data.ownedBoosts.Contains(boost.id)
                ? ShopRules.ToggleBoost(meta.Data, boost.id, boost.slot)
                : ShopRules.BuyBoost(meta.Data, boost.id, boost.price);
            if (changed) { meta.Persist(); Changed?.Invoke(); }
        }

        /// Achat ou équipement : la boutique redessine aussi les crédits.
        public event System.Action Changed;

        public void Render()
        {
            var save = meta?.Data;
            if (save == null || grid == null) return;
            grid.Clear();

            var boosts = db.boosts.Where(b => b != null).OrderBy(b => (int)b.rarity).ToList();
            if (boosts.Count == 0) return;
            var selected = boosts.Find(b => b.id == selectedId) ?? boosts.Find(IsEquipped) ?? boosts[0];
            selectedId = selected.id;

            Rarity? lastRarity = null;
            foreach (var boost in boosts)
            {
                if (lastRarity != boost.rarity) ShopTiles.AddRarityHeader(grid, boost.rarity);
                lastRarity = boost.rarity;
                var captured = boost.id;
                grid.Add(ShopTiles.Build(new ShopTiles.Cell
                {
                    Icon = boost.icon, Fallback = IconOf(boost.slot), Rarity = boost.rarity,
                    Name = boost.displayName, Detail = StatText(boost),
                    Selected = boost == selected, Owned = save.ownedBoosts.Contains(boost.id), Equipped = IsEquipped(boost),
                }, () => { selectedId = captured; Render(); }));
            }

            itemName.text = selected.displayName.ToUpperInvariant();
            itemDetail.text = StatText(selected);
            showcase?.Show("boost:" + selected.id, selected.modelPrefab, Quaternion.identity, ViewFraction);

            bool owned = save.ownedBoosts.Contains(selected.id), equipped = IsEquipped(selected);
            action.EnableInClassList("on", equipped);
            if (!owned) { ShopTiles.SetBuy(action, selected.price, save.money); return; }
            action.EnableInClassList("buy", false);
            action.SetEnabled(true);
            action.text = equipped ? "✓ ÉQUIPÉ · RETIRER" : "ÉQUIPER";
        }

        // web: statTxt (main.js:1526)
        static string StatText(BoostData b) => b.stat switch
        {
            BoostStat.Health => $"+{b.bonus:0} de vie",
            BoostStat.Speed => $"+{Mathf.RoundToInt(b.bonus * 100)} % de vitesse",
            BoostStat.Regen => $"+{b.bonus:0} de régénération",
            _ => "",
        };

        static TacticalIconType IconOf(BoostSlot slot) => slot switch
        {
            BoostSlot.Vest => TacticalIconType.Cube,
            BoostSlot.Boots => TacticalIconType.Runner,
            BoostSlot.Medal => TacticalIconType.Trophy,
            _ => TacticalIconType.Ring,
        };
    }
}
