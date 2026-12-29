using System.Collections.Generic;
using System.Linq;
using Game.Data;
using Game.Data.Rules;
using Game.Data.Save;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Runtime
{
    /// Rendu + actions de l'onglet Accessoires de la boutique (Task 13) : délégué par
    /// ShopScreenController comme ShopWeaponsTab/ShopCharacterTab (Tasks 11-12) — parité web
    /// `renderShop` branche par défaut sur l'onglet accessoires (main.js:1546-1602), 3 sous-onglets
    /// Masque/Costume/Danses (`shopAccSlot`, data-accslot, main.js:1548-1551).
    ///
    /// Masque/Costume : grille de tuiles (cadenas si non possédé, badge rareté), clic = essai en
    /// direct (`stage.PreviewAccessory` — mesh attaché à un os côté web, ici surimpression PNG près
    /// du perso, écart assumé spec §4.5) + une seule barre d'achat sous la grille, ciblant l'article
    /// "en focus" (aperçu courant, sinon l'équipé — parité web l.1567/1572).
    ///
    /// Danses : chaque tuile est autonome (pas de barre d'achat partagée) : « ▶ » joue toujours le
    /// clip (même non possédée, `stage.PlayDance`), puis Acheter si non possédée sinon
    /// Choisir/Sélect. (parité web l.1552-1563). Compteur "N/3" reflète `save.selectedDances.Count`
    /// réel (ToggleDanceSelection est FIFO au-delà de 3, jamais un refus par plafond).
    public class ShopAccessoriesTab
    {
        readonly GameDatabase db;
        readonly MetaProgress meta;
        readonly LobbyCharacterStage stage;

        VisualElement content;
        readonly Dictionary<string, Button> subTabButtons = new Dictionary<string, Button>();
        VisualElement accView, danceView;
        ScrollView accGrid, danceGrid;
        Label danceCounter;

        Button accBuyButton, accEquipButton;
        Label accEquippedBadge, accItemName, accStats, accSet;

        string activeSlot = "helmet"; // "helmet" | "costume" | "dance" — parité web shopAccSlot
        // web: shopAccPreview = {helmet:null, costume:null} (main.js:220) — aperçus indépendants par slot.
        readonly Dictionary<AccessoryType, string> preview = new Dictionary<AccessoryType, string>();

        string focusAccessoryId;

        public ShopAccessoriesTab(GameDatabase database, MetaProgress metaProgress, LobbyCharacterStage lobbyStage)
        {
            db = database;
            meta = metaProgress;
            stage = lobbyStage;
        }

        public void Wire(VisualElement tabContent)
        {
            content = tabContent;
            if (content == null) return;

            WireSubTab("helmet", "mask");
            WireSubTab("costume", "costume");
            WireSubTab("dance", "dance");

            accView = content.Q<VisualElement>("shop-acc-view");
            danceView = content.Q<VisualElement>("shop-dance-view");
            accGrid = content.Q<ScrollView>("shop-acc-grid");
            danceGrid = content.Q<ScrollView>("shop-dance-grid");
            danceCounter = content.Q<Label>("shop-dance-counter");

            accBuyButton = content.Q<Button>("shop-acc-buy");
            accEquipButton = content.Q<Button>("shop-acc-equip");
            accEquippedBadge = content.Q<Label>("shop-acc-equipped-badge");
            accItemName = content.Q<Label>("shop-acc-name");

            // Vrais effets en partie de l'article regardé, puis bonus quand masque et costume vont ensemble.
            accStats = GearLabel("shop-acc-stats");
            accSet = GearLabel("shop-acc-set");
            var buybar = accItemName.parent;
            buybar.Insert(buybar.IndexOf(accItemName) + 1, accStats);
            buybar.Insert(buybar.IndexOf(accStats) + 1, accSet);

            // Grille en flex-wrap façon grille (le ScrollView reste vertical, un seul réglage — pas de
            // classe USS dédiée par grille, comportement identique masque/costume/danses).
            ShopTiles.SetupWrap(accGrid);
            ShopTiles.SetupWrap(danceGrid);

            accBuyButton.clicked += () =>
            {
                var a = FindAccessory(focusAccessoryId);
                if (a == null || meta?.Data == null) return;
                if (ShopRules.BuyAccessory(meta.Data, a.id, a.price)) { meta.Persist(); Changed?.Invoke(); }
            };
            accEquipButton.clicked += () =>
            {
                var a = FindAccessory(focusAccessoryId);
                if (a == null || meta?.Data == null) return;
                if (!ShopRules.EquipAccessory(meta.Data, a.id, a.accessoryType)) return;
                meta.Persist();
                // Le perso garde l'article sur lui, dans la boutique comme à l'accueil.
                if (a.accessoryType == AccessoryType.Helmet) stage?.SetEquippedHelmet(a.id);
                else stage?.SetEquippedCostume(a.id);
                Changed?.Invoke();
            };

            Render();
        }

        static Label GearLabel(string name)
        {
            var label = new Label { name = name };
            label.AddToClassList("buybar-detail");
            label.style.whiteSpace = WhiteSpace.Normal;
            return label;
        }

        void RenderGear(SaveData save, AccessoryData focus)
        {
            var config = GearCatalog.Config;
            var item = GearRules.Item(config, focus.id);
            var set = GearRules.SetOf(config, focus.id);
            accStats.text = item != null ? string.Join("  ·  ", GearRules.Lines(item.stats)) : "";
            accStats.style.display = accStats.text.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            accSet.style.display = set != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (set == null) return;
            bool mask = focus.accessoryType == AccessoryType.Helmet;
            save.equipped.TryGetValue(mask ? "costume" : "helmet", out string other);
            bool complete = other == (mask ? set.costume : set.helmet);
            string bonus = string.Join(", ", GearRules.Lines(set.stats));
            accSet.text = complete ? $"✓ ENSEMBLE {set.displayName.ToUpperInvariant()} : {bonus}"
                : $"ENSEMBLE {set.displayName.ToUpperInvariant()} : {bonus} avec {(mask ? "le costume" : "le masque")} assorti";
            accSet.style.color = complete ? new Color(0.09f, 0.5f, 0.26f) : new Color(0.42f, 0.25f, 0.85f);
        }

        void WireSubTab(string key, string uxmlSuffix)
        {
            var button = content.Q<Button>($"shop-acc-subtab-{uxmlSuffix}");
            if (button == null) return;
            subTabButtons[key] = button;
            button.clicked += () => SelectSlot(key);
        }

        AccessoryData FindAccessory(string id) => string.IsNullOrEmpty(id) ? null
            : System.Array.Find(db.accessories, a => a != null && a.id == id);

        // web: data-accslot (main.js:1623) — pas de clearAccessoryPreview ici (les aperçus sont
        // indépendants par slot masque/costume, contrairement à un changement d'onglet complet de la
        // boutique — voir ShopScreenController.SwitchTab, qui appelle stage.ClearAccessoryPreview()).
        void SelectSlot(string slot)
        {
            activeSlot = slot;
            Render();
        }

        public void Render()
        {
            var save = meta?.Data;
            if (save == null || content == null) return;

            foreach (var kv in subTabButtons) kv.Value.EnableInClassList("on", kv.Key == activeSlot);

            bool isDance = activeSlot == "dance";
            var hint = content.Q<Label>(className: "side-hint");
            if (hint != null) hint.style.display = isDance ? DisplayStyle.None : DisplayStyle.Flex; // la danse a sa propre consigne
            if (accView != null) accView.style.display = isDance ? DisplayStyle.None : DisplayStyle.Flex;
            if (danceView != null) danceView.style.display = isDance ? DisplayStyle.Flex : DisplayStyle.None;

            if (isDance) RenderDances(save);
            else RenderAccessories(save, activeSlot == "helmet" ? AccessoryType.Helmet : AccessoryType.Costume);
        }

        void RenderAccessories(SaveData save, AccessoryType type)
        {
            if (accGrid == null) return;
            accGrid.Clear();

            var items = db.accessories.Where(a => a != null && a.accessoryType == type)
                .OrderBy(a => (int)a.rarity).ToList();

            string slotKey = type == AccessoryType.Helmet ? "helmet" : "costume";
            save.equipped.TryGetValue(slotKey, out string equippedId);
            preview.TryGetValue(type, out string previewId);

            // web l.1572 : focus = aperçu courant, sinon l'équipé, sinon le 1er article payant, sinon le 1er.
            var focus = FindAccessory(previewId) ?? FindAccessory(equippedId)
                ?? items.FirstOrDefault(i => i.price > 0) ?? items.FirstOrDefault();

            Rarity? lastRarity = null;
            foreach (var candidate in items)
            {
                if (lastRarity != candidate.rarity)
                {
                    ShopTiles.AddRarityHeader(accGrid, candidate.rarity);
                    lastRarity = candidate.rarity;
                }

                bool owned = save.ownedAccessories.Contains(candidate.id);
                bool active = focus != null && candidate.id == focus.id;

                var captured = candidate;
                var tile = ShopTiles.Build(new ShopTiles.Cell
                {
                    Icon = candidate.ResolveIcon(db.placeholders),
                    Fallback = type == AccessoryType.Helmet ? Game.Runtime.UI.Tactical.TacticalIconType.Person
                                                            : Game.Runtime.UI.Tactical.TacticalIconType.Cube,
                    Rarity = candidate.rarity, Name = candidate.displayName,
                    Detail = string.Join("\n", GearRules.Lines(GearRules.Item(GearCatalog.Config, candidate.id)?.stats)),
                    Selected = active, Owned = owned, Equipped = candidate.id == equippedId,
                }, () =>
                {
                    preview[captured.accessoryType] = captured.id;
                    TryOn(captured);
                    Render();
                });
                tile.name = candidate.id;
                accGrid.Add(tile);
            }

            RenderAccessoryBuyBar(save, focus, equippedId);
        }

        // web acc-buy-bar (main.js:1592-1601) : bouton/badge SEUL pleine largeur — le nom et la
        // rareté ne sont pas rappelés dans la barre (point 4 feedback n°3).
        /// Essayage immédiat sur le perso, même non possédé (« Aucun » retire l'article). Un article sans
        /// modèle 3D n'est pas essayable : on ne colle pas son image à plat sur le perso.
        void TryOn(AccessoryData accessory)
        {
            if (accessory.modelPrefab != null || accessory.id.EndsWith(":none")) stage?.PreviewAccessory(accessory.id);
            else stage?.ClearAccessoryPreview();
        }

        /// Achat ou équipement : la boutique redessine aussi les crédits.
        public event System.Action Changed;

        void RenderAccessoryBuyBar(SaveData save, AccessoryData focus, string equippedId)
        {
            if (focus == null)
            {
                focusAccessoryId = null;
                accBuyButton.style.display = DisplayStyle.None;
                accEquipButton.style.display = DisplayStyle.None;
                accEquippedBadge.style.display = DisplayStyle.None;
                return;
            }

            focusAccessoryId = focus.id;

            bool owned = save.ownedAccessories.Contains(focus.id);
            bool equipped = equippedId == focus.id;

            if (accItemName != null) accItemName.text = focus.displayName.ToUpperInvariant();
            RenderGear(save, focus);
            accEquippedBadge.style.display = equipped ? DisplayStyle.Flex : DisplayStyle.None;
            accEquipButton.style.display = (owned && !equipped) ? DisplayStyle.Flex : DisplayStyle.None;
            accBuyButton.style.display = owned ? DisplayStyle.None : DisplayStyle.Flex;
            if (!owned)
            {
                ShopTiles.SetBuy(accBuyButton, focus.price, save.money);
            }
        }

        void RenderDances(SaveData save)
        {
            if (danceGrid == null) return;
            danceGrid.Clear();

            if (danceCounter != null) danceCounter.text = $"CLIQUE UNE DANSE POUR LA VOIR · {save.selectedDances.Count}/3 EN PARTIE (TOUCHES 1, 2, 3)";

            var dances = db.dances.Where(d => d != null).OrderBy(d => (int)d.rarity).ToList();
            Rarity? lastRarity = null;
            foreach (var dance in dances)
            {
                if (lastRarity != dance.rarity)
                {
                    ShopTiles.AddRarityHeader(danceGrid, dance.rarity);
                    lastRarity = dance.rarity;
                }

                bool owned = save.ownedDances.Contains(dance.id);
                bool selected = save.selectedDances.Contains(dance.id);

                // Cliquer la tuile fait danser le perso ; le bouton du bas achète, ajoute ou retire.
                var capturedId = dance.id;
                var capturedPrice = dance.price;
                var tile = new VisualElement();
                tile.AddToClassList("acctile");
                tile.AddToClassList("dcard");
                tile.EnableInClassList("active", selected);
                tile.EnableInClassList("owned", owned);
                tile.AddManipulator(new Clickable(() => stage?.PlayDance(capturedId)));

                var name = new Label(dance.displayName) { pickingMode = PickingMode.Ignore };
                name.AddToClassList("gridcell-name");
                tile.Add(name);

                var thumb = new VisualElement { pickingMode = PickingMode.Ignore };
                thumb.AddToClassList("acctile-thumb");
                thumb.Add(Game.Runtime.UI.Tactical.TacticalIcon.Create(
                    Game.Runtime.UI.Tactical.TacticalIconType.Runner, ShopTiles.RarityColor(dance.rarity), 60f));
                tile.Add(thumb);

                var action = new Button();
                action.AddToClassList("tile-action");
                if (!owned)
                {
                    action.text = $"{capturedPrice} CR";
                    action.AddToClassList("buy");
                    action.SetEnabled(save.money >= capturedPrice);
                    action.clicked += () =>
                    {
                        if (ShopRules.BuyDance(meta.Data, capturedId, capturedPrice)) { meta.Persist(); Changed?.Invoke(); }
                    };
                }
                else
                {
                    action.text = selected ? $"✓ TOUCHE {save.selectedDances.IndexOf(dance.id) + 1}" : "AJOUTER";
                    action.EnableInClassList("on", selected);
                    action.clicked += () =>
                    {
                        if (ShopRules.ToggleDanceSelection(meta.Data, capturedId)) { meta.Persist(); Render(); }
                    };
                }
                tile.Add(action);
                danceGrid.Add(tile);
            }
        }
    }
}
