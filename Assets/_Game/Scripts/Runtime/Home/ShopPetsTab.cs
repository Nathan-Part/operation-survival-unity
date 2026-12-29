using System;
using System.Linq;
using Game.Data;
using Game.Data.Rules;
using Game.Data.Save;
using Game.Runtime.UI.Tactical;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Runtime
{
    /// Onglet Familiers : voir, acheter, choisir et faire évoluer. L'onglet se construit ici, sans toucher à ShopPanel.uxml ni à Shop.uss.
    public class ShopPetsTab
    {
        public const string Id = "pets";
        const float EvolveSeconds = 4f, FlashAt = 2f;
        static readonly Color Ink = new Color(0.09f, 0.10f, 0.15f), Soft = new Color(0.29f, 0.32f, 0.39f), Purple = new Color(0.486f, 0.302f, 1f),
            Green = new Color(0.09f, 0.5f, 0.26f), Card = new Color(1f, 1f, 1f, 0.92f);

        readonly GameDatabase db;
        readonly MetaProgress meta;
        readonly PetStage stage = new PetStage();

        VisualElement tabIcon, side, drag, forms, needs, overlay, flash, replace;
        ScrollView list;
        Label name, level, description, overlayTitle, overlayName, overlayPower;
        VisualElement xpFill, body;
        Label xpText, bite, health, duration;
        Button main, evolve, addToLoadout;
        string selectedId;
        int shownForm;
        bool visible, replacing, swapped;
        float evolveStart = -1f;
        Vector2 pressedAt; float dragged; bool dragging;

        /// Achat, choix ou évolution : la boutique redessine aussi les crédits.
        public event Action Changed;

        public PetStage Stage => stage;
        public bool Evolving => evolveStart >= 0f;

        public ShopPetsTab(GameDatabase database, MetaProgress metaProgress) { db = database; meta = metaProgress; }

        // --- Construction
        /// Ajoute le bouton du rail et la page ; à appeler avant que la boutique ne relie ses onglets.
        public static void Build(VisualElement shop)
        {
            var rail = shop.Q("shop-rail"); var content = shop.Q("shop-content");
            if (rail == null || content == null || shop.Q("shop-tab-pets") != null) return;
            var button = new Button { name = "shop-tab-pets", text = "" };
            button.AddToClassList("shop-tab");
            var icon = new Image { name = "shop-tab-pets-icon", sprite = StreakGauge.Icon("dog"), pickingMode = PickingMode.Ignore };
            icon.AddToClassList("shop-tab-icon");
            button.Add(icon);
            var label = new Label("FAMILIERS") { pickingMode = PickingMode.Ignore };
            label.AddToClassList("shop-tab-label");
            button.Add(label);
            rail.Add(button);

            var page = new VisualElement { name = "shop-tab-content-pets", pickingMode = PickingMode.Ignore };
            page.AddToClassList("shop-tab-content"); page.AddToClassList("hidden");
            content.Add(page);
        }

        public void Wire(VisualElement shop, VisualElement page)
        {
            tabIcon = shop.Q("shop-tab-pets-icon");
            drag = new VisualElement { name = "pets-view" }; // zone du modèle : tourner, toucher
            Fill(drag);
            drag.RegisterCallback<PointerDownEvent>(e => { dragging = true; dragged = 0f; pressedAt = e.position; drag.CapturePointer(e.pointerId); });
            drag.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (!dragging) return;
                float dx = e.position.x - pressedAt.x; pressedAt = e.position; dragged += Mathf.Abs(dx);
                stage.Turn(-dx * 0.5f);
            });
            drag.RegisterCallback<PointerUpEvent>(e => { if (!dragging) return; dragging = false; drag.ReleasePointer(e.pointerId); if (dragged < 12f) stage.Attack(); });
            page.Add(drag);

            side = new VisualElement { name = "pets-panel" };
            side.AddToClassList("shop-side-panel");
            page.Add(side);
            var head = Row(side); head.style.justifyContent = Justify.SpaceBetween;
            name = new Label { name = "pets-name" }; name.AddToClassList("side-title"); head.Add(name);
            level = Text(head, 24, Purple, true, "pets-level");
            list = new ScrollView(ScrollViewMode.Horizontal) { name = "pets-list", horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            list.style.flexShrink = 0; list.style.marginTop = 4;
            side.Add(list);

            var scroll = new ScrollView(ScrollViewMode.Vertical) { name = "pets-scroll", horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            scroll.AddToClassList("acc-grid");
            side.Add(scroll);
            body = scroll.contentContainer;
            description = Text(body, 18, Soft, false, "pets-description");

            var bar = new VisualElement(); bar.style.height = 12; bar.style.marginTop = 8; bar.style.backgroundColor = new Color(0f, 0f, 0f, 0.12f); Round(bar, 6);
            xpFill = new VisualElement { name = "pets-xp-fill" }; xpFill.style.height = 12; xpFill.style.backgroundColor = Purple; Round(xpFill, 6);
            bar.Add(xpFill); body.Add(bar);
            xpText = Text(body, 17, Soft, false, "pets-xp");

            var stats = Row(body); stats.style.marginTop = 6; stats.style.justifyContent = Justify.SpaceBetween;
            bite = Stat(stats, "MORSURE", "pets-bite"); health = Stat(stats, "VIE", "pets-health"); duration = Stat(stats, "DURÉE", "pets-duration");

            Text(body, 20, Ink, true, null).text = "LES 3 FORMES";
            forms = Row(body); forms.name = "pets-forms"; forms.style.justifyContent = Justify.SpaceBetween;
            needs = new VisualElement { name = "pets-needs" }; needs.style.marginTop = 8; body.Add(needs);

            var foot = new VisualElement(); foot.AddToClassList("acc-buybar"); side.Add(foot);
            var buttons = Row(foot); // côte à côte : plus de place pour les informations
            evolve = Cta(buttons, "pets-evolve", Evolve);
            main = Cta(buttons, "pets-action", Act);
            foreach (var b in new[] { evolve, main }) { b.style.flexGrow = 1; b.style.flexBasis = 0; b.style.fontSize = 22; }
            evolve.style.marginRight = 8;
            addToLoadout = Cta(foot, "pets-add", AddToLoadout);
            replace = Row(foot); replace.name = "pets-replace"; replace.style.justifyContent = Justify.SpaceBetween;

            BuildOverlay(shop);
        }

        void BuildOverlay(VisualElement shop)
        {
            overlay = new VisualElement { name = "pets-evolution" };
            Fill(overlay); overlay.style.display = DisplayStyle.None;
            overlay.style.alignItems = Align.Center; overlay.style.paddingTop = 70;
            overlay.style.backgroundColor = new Color(0.03f, 0.02f, 0.08f, 0.55f);
            flash = new VisualElement { pickingMode = PickingMode.Ignore }; Fill(flash); flash.style.backgroundColor = Color.white; flash.style.opacity = 0f;
            overlay.Add(flash);
            overlayTitle = Text(overlay, 34, new Color(0.8f, 0.72f, 1f), true, "pets-evolution-title");
            overlayName = Text(overlay, 64, Color.white, true, "pets-evolution-name");
            overlayPower = Text(overlay, 28, Color.white, false, "pets-evolution-power");
            var next = Cta(overlay, "pets-evolution-continue", EndEvolution);
            next.text = "CONTINUER"; next.style.width = 340; next.style.position = Position.Absolute; next.style.bottom = 60; next.style.backgroundColor = Purple; next.style.color = Color.white;
            foreach (var t in new[] { overlayTitle, overlayName, overlayPower }) t.style.unityTextAlign = TextAnchor.MiddleCenter;
            shop.Add(overlay);
        }

        static void Fill(VisualElement e) { e.style.position = Position.Absolute; e.style.left = e.style.right = e.style.top = e.style.bottom = 0; }
        static void Round(VisualElement e, float r) => e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = r;
        static void Border(VisualElement e, float w, Color c)
        {
            e.style.borderTopWidth = e.style.borderBottomWidth = e.style.borderLeftWidth = e.style.borderRightWidth = w;
            e.style.borderTopColor = e.style.borderBottomColor = e.style.borderLeftColor = e.style.borderRightColor = c;
        }

        static VisualElement Row(VisualElement parent) { var r = new VisualElement(); r.style.flexDirection = FlexDirection.Row; r.style.flexShrink = 0; parent.Add(r); return r; }

        static Label Text(VisualElement parent, int size, Color color, bool bold, string id)
        {
            var t = new Label { name = id, pickingMode = PickingMode.Ignore };
            if (bold) t.AddToClassList("buybar-name");
            t.style.fontSize = size; t.style.color = color; t.style.whiteSpace = WhiteSpace.Normal; t.style.unityTextAlign = TextAnchor.MiddleLeft;
            parent.Add(t);
            return t;
        }

        static Label Stat(VisualElement parent, string caption, string id)
        {
            var box = new VisualElement(); box.style.width = Length.Percent(32); box.style.backgroundColor = Card; Round(box, 6); box.style.paddingTop = box.style.paddingBottom = 4;
            parent.Add(box);
            var small = Text(box, 16, Soft, false, null); small.text = caption; small.style.unityTextAlign = TextAnchor.MiddleCenter;
            var value = Text(box, 24, Ink, true, id); value.style.unityTextAlign = TextAnchor.MiddleCenter;
            return value;
        }

        static Button Cta(VisualElement parent, string id, Action action)
        {
            var b = new Button(action) { name = id };
            b.AddToClassList("shop-cta");
            b.style.minHeight = 52; b.style.whiteSpace = WhiteSpace.Normal;
            parent.Add(b);
            return b;
        }

        // --- Affichage
        PetEntry Current => PetCatalog.Shown(db.placeholders).Find(p => p.id == selectedId) ?? PetCatalog.Selected(meta.Data, db.placeholders);

        public void SetActive(bool active)
        {
            if (tabIcon is Image icon) icon.tintColor = active ? Color.white : new Color(0.137f, 0.157f, 0.22f);
            if (visible == active) return;
            visible = active;
            if (active) { selectedId = null; shownForm = 0; replacing = false; Render(); }
            else { if (Evolving) EndEvolution(); stage.Clear(); }
        }

        public void Tick()
        {
            if (!visible) return;
            if (Evolving) TickEvolution();
            stage.Tick();
        }

        public void Render()
        {
            var save = meta?.Data; var cfg = PetCatalog.Config;
            if (save == null || cfg == null || list == null || !visible) return;
            var pet = Current;
            if (pet == null) return;
            selectedId = pet.id;
            var worn = PetCatalog.Selected(save, db.placeholders);
            bool owned = PetRules.Owns(save, pet);
            int form = PetRules.Form(save, pet), look = PetRules.Look(save, pet), lvl = PetRules.Level(cfg, PetRules.Of(save, pet.id).xp);
            if (shownForm < 1 || shownForm > pet.forms.Length) shownForm = look;

            list.Clear();
            foreach (var p in PetCatalog.Shown(db.placeholders))
            {
                var captured = p.id;
                var tile = ShopTiles.Build(new ShopTiles.Cell
                {
                    Icon = Resources.Load<Sprite>("Pets/" + PetRules.Key(p.id)) ?? StreakGauge.Icon("dog"), Fallback = TacticalIconType.Person,
                    Rarity = p.price > 0 ? Rarity.Epic : Rarity.Rare, Name = p.displayName, Selected = p == pet, Owned = PetRules.Owns(save, p), Equipped = p == worn,
                    Detail = PetRules.Owns(save, p) ? "Niveau " + PetRules.Level(cfg, PetRules.Of(save, p.id).xp) : p.price + " CR",
                }, () => { selectedId = captured; shownForm = 0; replacing = false; Render(); });
                tile.name = "pet-" + PetRules.Key(p.id);
                list.Add(tile);
            }

            var shown = PetCatalog.FormOf(pet, shownForm);
            name.text = (shown != null ? shown.displayName : pet.displayName).ToUpperInvariant();
            level.text = lvl >= cfg.maxLevel ? $"NIVEAU {lvl} · MAX" : $"NIVEAU {lvl}";
            description.text = pet.description;
            var (have, need) = PetRules.Step(cfg, PetRules.Of(save, pet.id).xp);
            xpFill.style.width = Length.Percent(need == 0 ? 100f : 100f * have / need);
            xpText.text = need == 0 ? "Niveau maximum" : $"Expérience : {have} / {need}";
            var power = StreakRules.PowerOf(db);
            bite.text = $"{power.petShare * PetRules.BiteMult(cfg, lvl) * 100f:0} %";
            health.text = $"{PetRules.Health(cfg, power.petHealth, lvl):0}";
            duration.text = $"{PetRules.Seconds(cfg, lvl):0} s";

            forms.Clear();
            for (int i = 1; i <= pet.forms.Length; i++) forms.Add(FormCard(pet, i, form, look, owned));
            RenderNeeds(save, cfg, pet, owned, lvl);

            // Bouton principal : acheter, choisir, ou remettre l'aspect d'une ancienne forme.
            bool lookDiffers = owned && shownForm <= form && shownForm != look;
            main.EnableInClassList("on", owned && pet == worn && !lookDiffers);
            if (!owned) ShopTiles.SetBuy(main, pet.price, save.money);
            else
            {
                main.EnableInClassList("buy", false);
                main.text = lookDiffers ? "PRENDRE CET ASPECT" : pet == worn ? "✓ CHOISI" : "CHOISIR";
                main.SetEnabled(lookDiffers || pet != worn);
            }

            bool inLoadout = save.selectedLoadout.Contains("dog");
            addToLoadout.style.display = owned && pet == worn && !inLoadout ? DisplayStyle.Flex : DisplayStyle.None;
            addToLoadout.text = replacing ? "REMPLACER LAQUELLE ?" : "L'AJOUTER À MES SÉRIES";
            replace.Clear();
            replace.style.display = replacing && !inLoadout ? DisplayStyle.Flex : DisplayStyle.None;
            if (replacing && !inLoadout)
                foreach (var key in save.selectedLoadout.ToArray())
                {
                    var b = Cta(replace, "pets-replace-" + key, () => Replace(key));
                    b.text = HudLoadout.LabelOf(key).ToUpperInvariant(); b.style.width = Length.Percent(32); b.style.fontSize = 17;
                }

            bool locked = shownForm > form;
            stage.Show($"{PetRules.Key(pet.id)}:{shownForm}", PetCatalog.Variant(db.placeholders, pet, shownForm), shown != null ? shown.scale : 1f, pet.glowColor,
                PetCatalog.Glow(cfg, pet, shownForm, lvl), locked);
        }

        VisualElement FormCard(PetEntry pet, int index, int form, int look, bool owned)
        {
            var data = pet.forms[index - 1];
            bool won = owned && index <= form;
            var card = new VisualElement { name = "pet-form-" + index };
            card.style.width = Length.Percent(32); card.style.minHeight = 112; card.style.backgroundColor = Card; Round(card, 8);
            card.style.paddingLeft = card.style.paddingRight = 6; card.style.paddingTop = card.style.paddingBottom = 6;
            Border(card, 3, index == shownForm ? Purple : new Color(0f, 0f, 0f, 0.08f));
            card.AddManipulator(new Clickable(() => { shownForm = index; Render(); }));
            var state = Text(card, 16, won ? Green : Soft, true, null);
            state.text = won ? (index == look ? "✓ FORME " : "FORME ") + index : index == 1 ? "FORME 1" : $"FORME {index} · NIV. {data.level}";
            Text(card, 20, won || index == 1 ? Ink : Soft, true, null).text = data.displayName;
            Text(card, 16, Soft, false, null).text = data.powerText;
            return card;
        }

        void RenderNeeds(SaveData save, PetConfig cfg, PetEntry pet, bool owned, int lvl)
        {
            needs.Clear();
            var next = owned ? PetRules.Next(save, pet) : null;
            evolve.style.display = next != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (next == null)
            {
                if (owned) Text(needs, 19, Green, true, null).text = "Forme finale obtenue.";
                return;
            }
            int done = PetRules.MissionDone(save, pet, next);
            Text(needs, 20, Ink, true, null).text = "POUR DEVENIR " + next.displayName.ToUpperInvariant();
            Need(lvl >= next.level, $"Niveau {next.level} (tu es niveau {lvl})");
            Need(done >= next.missionCount, $"{MissionText(next)} : {done} / {next.missionCount}");
            Need(save.money >= next.price, save.money >= next.price ? $"{next.price} CR" : $"{next.price} CR (il te manque {next.price - save.money} CR)");
            bool can = PetRules.CanEvolve(save, cfg, pet);
            evolve.text = "FAIRE ÉVOLUER";
            evolve.EnableInClassList("buy", true);
            evolve.SetEnabled(can);
        }

        void Need(bool ok, string text)
        {
            var row = Row(needs);
            var mark = Text(row, 19, ok ? Green : Soft, true, null); mark.text = ok ? "✓" : "–"; mark.style.width = 24;
            Text(row, 19, ok ? Green : Ink, false, null).text = text;
        }

        public static string MissionText(PetForm form) => form.mission switch
        {
            PetMission.KillsByPet => "Ennemis éliminés par lui",
            PetMission.KillsWithPet => "Ennemis éliminés avec lui",
            PetMission.WavesWithPet => "Vagues finies quand il est là",
            PetMission.BossesWithPet => "Boss battus avec sa série choisie",
            _ => "Mission",
        };

        // --- Actions
        void Done() { meta.Persist(); Changed?.Invoke(); }

        void Act()
        {
            var save = meta.Data; var pet = Current;
            if (pet == null) return;
            bool done;
            if (!PetRules.Owns(save, pet)) done = PetRules.Buy(save, pet) && PetRules.Select(save, pet);
            else if (shownForm <= PetRules.Form(save, pet) && shownForm != PetRules.Look(save, pet)) done = PetRules.SetLook(save, pet, shownForm);
            else done = PetRules.Select(save, pet);
            if (done) Done();
        }

        void AddToLoadout()
        {
            var save = meta.Data;
            if (save.selectedLoadout.Count < 3) { ShopRules.ToggleLoadout(save, "dog"); Done(); return; }
            replacing = !replacing;
            Render();
        }

        void Replace(string key)
        {
            int at = meta.Data.selectedLoadout.IndexOf(key);
            if (at < 0) return;
            meta.Data.selectedLoadout[at] = "dog";
            replacing = false;
            Done();
        }

        // --- Évolution : silhouette, lumière, nouvelle forme
        void Evolve()
        {
            var pet = Current;
            if (Evolving || pet == null || !PetRules.Evolve(meta.Data, PetCatalog.Config, pet)) return;
            shownForm = PetRules.Form(meta.Data, pet) - 1; // l'ancienne forme d'abord
            Done(); // payé et enregistré avant l'animation : la quitter ne perd rien
            var form = PetCatalog.FormOf(pet, shownForm + 1);
            overlayTitle.text = "ÉVOLUTION";
            overlayName.text = form.displayName.ToUpperInvariant(); overlayPower.text = form.powerText;
            overlayName.style.opacity = overlayPower.style.opacity = 0f;
            overlay.style.display = DisplayStyle.Flex; overlay.BringToFront();
            side.style.visibility = Visibility.Hidden; // seul le familier compte
            swapped = false; evolveStart = Time.unscaledTime;
        }

        void TickEvolution()
        {
            float t = Time.unscaledTime - evolveStart;
            stage.Turn(Time.unscaledDeltaTime * (t < FlashAt ? 60f + 240f * t : 20f));
            if (t < FlashAt)
            {
                stage.Glow?.SetShade(Mathf.Clamp01(t / 0.8f));
                flash.style.opacity = Mathf.Clamp01((t - 1.2f) / (FlashAt - 1.2f));
                return;
            }
            if (!swapped) Swap();
            float after = t - FlashAt;
            flash.style.opacity = Mathf.Clamp01(1f - after / 0.8f);
            overlayName.style.opacity = overlayPower.style.opacity = Mathf.Clamp01(after / 0.5f);
            if (t >= EvolveSeconds) EndEvolution();
        }

        void Swap()
        {
            swapped = true;
            shownForm = PetRules.Form(meta.Data, Current);
            Render();
            stage.Face(PetStage.Front - 40f); // finit de face
            stage.Attack();
        }

        void EndEvolution()
        {
            if (!Evolving) return;
            if (!swapped && visible) Swap();
            evolveStart = -1f;
            overlay.style.display = DisplayStyle.None;
            side.style.visibility = StyleKeyword.Null;
            flash.style.opacity = 0f;
        }
    }
}
