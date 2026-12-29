using System;
using Game.Data;
using Game.Data.Rules;
using Game.Runtime.UI.Tactical;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Runtime
{
    /// Rangée « Couleur » des onglets Armes et Personnage : la couleur d'origine puis la palette d'EconomyConfig.
    /// Toucher une pastille l'essaie aussitôt sur le modèle 3D ; le bouton achète, puis équipe.
    public class ShopPaintBar
    {
        readonly GameDatabase db;
        readonly MetaProgress meta;
        readonly Action<string> tryOn; // identifiant de couleur, vide = origine
        readonly int price;
        readonly string missingTarget;

        VisualElement host, swatches;
        Label title;
        Button action;
        string target, focus = "";

        /// Achat ou équipement : la boutique redessine aussi les crédits.
        public event Action Changed;

        public ShopPaintBar(GameDatabase database, MetaProgress metaProgress, int paintPrice, string missingTargetText, Action<string> tryOnPaint)
        {
            db = database; meta = metaProgress; price = paintPrice; missingTarget = missingTargetText; tryOn = tryOnPaint;
        }

        public void Wire(VisualElement container)
        {
            host = container;
            if (host == null) return;
            host.Clear();
            swatches = new VisualElement { name = "paint-swatches" };
            swatches.AddToClassList("paint-swatches");
            host.Add(swatches);
            var foot = new VisualElement();
            foot.AddToClassList("paint-foot");
            title = new Label { name = "paint-title" };
            title.AddToClassList("paint-title");
            foot.Add(title);
            action = new Button { name = "paint-action" };
            action.AddToClassList("shop-cta");
            action.AddToClassList("paint-action");
            action.clicked += Act;
            foot.Add(action);
            host.Add(foot);
        }

        /// Repart de la couleur portée (entrée dans l'onglet, autre modèle).
        public void Reset() => target = null;

        /// La place manque sur téléphone quand le panneau d'améliorations est ouvert : la rangée s'efface.
        public void Hide() { if (host != null) host.style.display = DisplayStyle.None; }

        public void Show(string targetId)
        {
            var save = meta?.Data;
            if (host == null || save == null) return;
            bool paintable = db.paintLibrary != null && db.economyConfig != null && db.paintLibrary.Has(targetId);
            host.style.display = paintable ? DisplayStyle.Flex : DisplayStyle.None;
            if (!paintable) return;
            if (target != targetId) { target = targetId; focus = ShopRules.PaintOf(save, targetId); }
            Render();
            tryOn(focus);
        }

        void Render()
        {
            var save = meta.Data;
            string worn = ShopRules.PaintOf(save, target);
            swatches.Clear();
            AddSwatch("", db.paintLibrary.OriginalHex(target), worn);
            foreach (var paint in db.economyConfig.paints) AddSwatch(paint.id, paint.colorHex, worn);
            foreach (var paint in db.economyConfig.packPaints) // seulement celles déjà gagnées
                if (ShopRules.OwnsPaint(save, target, paint.id)) AddSwatch(paint.id, paint.colorHex, worn);

            var current = db.economyConfig.FindPaint(focus);
            title.text = "COULEUR · " + (current != null ? current.displayName.ToUpperInvariant() : "D'ORIGINE");

            bool owned = ShopRules.OwnsPaint(save, target, focus);
            bool canUse = ShopRules.OwnsPaintTarget(save, target);
            action.EnableInClassList("buy", canUse && !owned);
            action.EnableInClassList("equip", canUse && owned && worn != focus);
            action.EnableInClassList("worn", canUse && owned && worn == focus);
            if (!canUse) { action.text = missingTarget; action.SetEnabled(false); }
            else if (!owned) ShopTiles.SetBuy(action, price, save.money);
            else { action.text = worn == focus ? "✓ ÉQUIPÉE" : "ÉQUIPER"; action.SetEnabled(worn != focus); }
        }

        /// La zone sensible dépasse la pastille : assez large pour un doigt.
        void AddSwatch(string id, string hex, string worn)
        {
            var cell = new VisualElement { name = "paint-" + (id == "" ? "original" : id) };
            cell.AddToClassList("paint-cell");
            cell.AddManipulator(new Clickable(() => { focus = id; Render(); tryOn(id); }));
            var dot = new VisualElement { pickingMode = PickingMode.Ignore };
            dot.AddToClassList("paint-dot");
            dot.EnableInClassList("original", id == "");
            dot.EnableInClassList("selected", id == focus);
            ColorUtility.TryParseHtmlString(hex, out var color);
            dot.style.backgroundColor = color;
            if (id == worn)
            {
                var check = new Label("✓") { pickingMode = PickingMode.Ignore };
                check.AddToClassList("acc-check");
                dot.Add(check);
            }
            else if (!ShopRules.OwnsPaint(meta.Data, target, id))
            {
                var badge = new VisualElement { pickingMode = PickingMode.Ignore };
                badge.AddToClassList("acc-lock");
                badge.Add(TacticalIcon.Create(TacticalIconType.Lock, Color.white, 13f));
                dot.Add(badge);
            }
            cell.Add(dot);
            swatches.Add(cell);
        }

        void Act()
        {
            var save = meta?.Data;
            if (save == null || target == null) return;
            bool done = ShopRules.OwnsPaint(save, target, focus)
                ? ShopRules.EquipPaint(save, target, focus)
                : ShopRules.BuyPaint(save, target, focus, price);
            if (!done) return;
            meta.Persist();
            Changed?.Invoke();
        }
    }
}
