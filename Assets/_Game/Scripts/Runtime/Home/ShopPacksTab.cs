using System;
using System.Globalization;
using Game.Data;
using Game.Data.Rules;
using Game.Data.Save;
using Game.Runtime.UI.Tactical;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Runtime
{
    /// Onglet Packs : choisir une caisse, lire ses chances, l'ouvrir. Payé en crédits gagnés en jouant, jamais autrement.
    /// Page à part, dans le style de l'accueil : Resources/Packs/PacksPage.uxml et .uss.
    public class ShopPacksTab
    {
        public const string Id = "packs";
        static readonly Color Ink = new Color(0.09f, 0.10f, 0.15f), Soft = new Color(0.83f, 0.78f, 0.93f), Green = new Color(0.45f, 1f, 0.6f);

        readonly GameDatabase db;
        readonly MetaProgress meta;
        readonly PackStage stage = new PackStage();
        readonly System.Random rng = new System.Random(Guid.NewGuid().GetHashCode());

        VisualElement shop, page, side, view, tabIcon, list, pityFill, odds, oddsTable, overlay, cards;
        Label tabBadge, pity, credits, title, word, openLabel, againLabel;
        Button open, again, finish;
        string selectedId;
        bool visible, revealed;
        Vector4 insets;

        /// Achat ou équipement : la boutique redessine aussi les crédits.
        public event Action Changed;
        /// Un cadeau vient d'être équipé : le personnage affiché doit suivre.
        public event Action Equipped;

        public PackStage Stage => stage;
        /// Pas de temps fixe pour filmer (captures) ; 0 = temps réel.
        public static float FilmStep;
        /// Ouverture ou résultat à l'écran.
        public bool Showing => overlay != null && overlay.style.display == DisplayStyle.Flex;

        static PackConfig Cfg => PackCatalog.Config;
        PackDef Current => Cfg.Find(selectedId) ?? Cfg.packs[0];

        public ShopPacksTab(GameDatabase database, MetaProgress metaProgress)
        {
            db = database; meta = metaProgress;
            stage.Sound += Play;
        }

        // --- Construction
        /// Ajoute le bouton du rail et la page ; à appeler avant que la boutique ne relie ses onglets.
        public static void Build(VisualElement shop)
        {
            var rail = shop.Q("shop-rail"); var content = shop.Q("shop-content");
            if (rail == null || content == null || PackCatalog.Config == null || shop.Q("shop-tab-packs") != null) return;
            var button = new Button { name = "shop-tab-packs", text = "" };
            button.AddToClassList("shop-tab");
            var icon = new Image { name = "shop-tab-packs-icon", sprite = PackCatalog.Icon("legende"), pickingMode = PickingMode.Ignore };
            icon.AddToClassList("shop-tab-icon");
            button.Add(icon);
            var label = new Label("PACKS") { pickingMode = PickingMode.Ignore };
            label.AddToClassList("shop-tab-label");
            button.Add(label);
            var badge = new Label { name = "shop-tab-packs-badge", pickingMode = PickingMode.Ignore };
            badge.AddToClassList("hub-badge");
            badge.style.top = 6;
            button.Add(badge);
            rail.Add(button);

            var tab = new VisualElement { name = "shop-tab-content-packs", pickingMode = PickingMode.Ignore };
            tab.AddToClassList("shop-tab-content"); tab.AddToClassList("hidden");
            content.Add(tab);
        }

        public void Wire(VisualElement shopPanel, VisualElement tab)
        {
            shop = shopPanel; page = tab;
            tabIcon = shop.Q("shop-tab-packs-icon");
            tabBadge = shop.Q<Label>("shop-tab-packs-badge");
            Resources.Load<VisualTreeAsset>("Packs/PacksPage").CloneTree(shop); // la feuille de style suit
            page.Add(shop.Q("packs-page"));
            view = page.Q("packs-view"); // toucher une caisse la choisit
            view.RegisterCallback<PointerDownEvent>(e =>
            {
                string id = stage.Pick(e.position.x / Mathf.Max(1f, shop.panel.visualTree.worldBound.width));
                if (id != null) Select(id);
            });
            side = page.Q("packs-panel"); Glass(side);
            side.RegisterCallback<GeometryChangedEvent>(e => side.EnableInClassList("packs-compact", e.newRect.height < 800f));
            list = page.Q("packs-list");
            pity = page.Q<Label>("packs-pity"); pityFill = page.Q("packs-pity-fill");
            Quiet("packs-odds-button", () => ShowOdds(true));
            open = Gold("packs-open", () => Open(Current.id)); openLabel = page.Q<Label>("packs-open-label");

            odds = shop.Q("packs-odds"); Glass(shop.Q("packs-odds-card")); oddsTable = shop.Q("packs-odds-table");
            odds.RegisterCallback<PointerDownEvent>(e => { if (e.target == odds) ShowOdds(false); });
            Quiet("packs-odds-close", () => ShowOdds(false));

            overlay = shop.Q("packs-opening"); cards = shop.Q("packs-gifts");
            title = shop.Q<Label>("packs-opening-title"); word = shop.Q<Label>("packs-legend-word"); credits = shop.Q<Label>("packs-opening-credits"); againLabel = shop.Q<Label>("packs-again-label");
            overlay.RegisterCallback<PointerDownEvent>(_ => { if (stage.Elapsed > 0.35f) stage.Skip(); }); // un double appui sur Ouvrir ne saute pas l'animation
            finish = Quiet("packs-finish", Finish);
            again = Gold("packs-again", () => { string id = meta.Data.packs.pending?.pack ?? Current.id; if (CanAgain(id)) { Dismiss(); Open(id); } });
        }

        // --- Formes de l'accueil
        Button Quiet(string id, Action action) { var b = new HubCard { Cut = 14f, Quiet = true }.Replace<HubCard>(shop, id); b.clicked += action; return b; }
        Button Gold(string id, Action action) { var b = new HubPlayButton().Replace<HubPlayButton>(shop, id); b.clicked += action; return b; }

        /// Panneau de verre sombre violet aux coins coupés, liseré lumineux.
        static void Glass(VisualElement panel) => panel.generateVisualContent += mgc =>
        {
            float w = panel.layout.width, h = panel.layout.height;
            if (!(w > 1f) || !(h > 1f)) return;
            var poly = HubShapes.Bevel(w, h, 30f, new Vector2[4]);
            HubShapes.Glow(mgc.painter2D, poly, new Color(0.55f, 0.25f, 1f), 9f);
            HubShapes.Fill(mgc, poly, p => Color.Lerp(new Color(0.075f, 0.067f, 0.15f, 0.93f), new Color(0.25f, 0.11f, 0.46f, 0.95f), Mathf.Pow(p.y / h, 3f) * 0.8f));
            HubShapes.Stroke(mgc.painter2D, HubShapes.Bevel(w, h, 26f, new Vector2[4], 9f), new Color(0.62f, 0.36f, 1f, 0.42f), 2f);
            HubShapes.Stroke(mgc.painter2D, poly, new Color(0.84f, 0.76f, 1f), 3.5f);
        };

        static VisualElement Box(VisualElement parent, string style) { var b = new VisualElement { pickingMode = PickingMode.Ignore }; b.AddToClassList(style); parent.Add(b); return b; }

        static Label Text(VisualElement parent, string style, string text, string id = null)
        {
            var t = new Label(text) { name = id, pickingMode = PickingMode.Ignore };
            t.AddToClassList(style);
            parent.Add(t);
            return t;
        }

        // --- Rayon
        public void SetActive(bool active)
        {
            if (tabIcon != null) tabIcon.style.opacity = 1f;
            if (visible == active) return;
            visible = active;
            if (active)
            {
                if (selectedId == null) selectedId = FirstFree() ?? Cfg.packs[0].id;
                Render();
                // Jeu fermé pendant une ouverture : les cadeaux sont déjà donnés, il reste à les montrer.
                if (meta.Data.packs.pending != null) ShowPending(false);
            }
            else
            {
                if (Showing) { if (revealed) Dismiss(); else HideOverlay(); }
                ShowOdds(false);
                stage.Clear();
            }
        }

        string FirstFree()
        {
            foreach (var p in Cfg.packs) if (PackRules.FreeReady(meta.Data, Cfg, p.id, PackCatalog.Today)) return p.id;
            return null;
        }

        void Select(string id) { selectedId = id; Render(); }

        /// Pastille du rail, à jour quel que soit l'onglet ouvert.
        public void RenderBadge()
        {
            if (tabBadge == null || meta?.Data == null) return;
            int free = PackRules.FreeCount(meta.Data, Cfg, PackCatalog.Today);
            tabBadge.text = free.ToString();
            tabBadge.style.display = free > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void Render()
        {
            var save = meta?.Data;
            if (save == null || list == null || !visible) return;
            RenderBadge();
            bool forced = PackRules.Forced(Cfg, save);
            list.Clear();
            foreach (var pack in Cfg.packs) list.Add(PackCard(save, pack, forced));

            int left = PackRules.UntilForced(Cfg, save);
            pity.text = left == 1 ? "Légendaire garanti dans le prochain pack !" : $"Légendaire garanti dans {left} packs au plus tard";
            pityFill.style.width = Length.Percent(100f * (Cfg.pityPacks - left + 1) / Cfg.pityPacks);
            SetOpen(open, openLabel, Current, save, "OUVRIR");
            if (odds.style.display == DisplayStyle.Flex) RenderOdds();
            ShowRow(false);
        }

        void SetOpen(Button button, Label label, PackDef pack, SaveData save, string verb)
        {
            bool free = PackRules.FreeReady(save, Cfg, pack.id, PackCatalog.Today), affordable = save.money >= pack.price;
            label.text = free ? $"{verb} · GRATUIT" : affordable ? $"{verb} · {pack.price} CR" : $"{pack.price} CR · IL TE MANQUE {pack.price - save.money} CR";
            button.SetEnabled(free || affordable);
        }

        VisualElement PackCard(SaveData save, PackDef pack, bool forced)
        {
            bool chosen = pack.id == Current.id, free = PackRules.FreeReady(save, Cfg, pack.id, PackCatalog.Today);
            var card = new HubCard { name = "pack-" + pack.id, Cut = 18f, Quiet = !chosen };
            card.AddToClassList("packs-card");
            card.clicked += () => Select(pack.id);
            var icon = new Image { sprite = PackCatalog.Icon(pack.id), pickingMode = PickingMode.Ignore };
            icon.AddToClassList("packs-icon"); card.Add(icon);
            var middle = Box(card, "packs-middle");
            Text(middle, "packs-name", pack.displayName.ToUpperInvariant());
            Text(middle, "packs-sure", pack.guaranteed == Rarity.Common ? "3 cadeaux surprise" : $"1 {ShopTiles.RarityName(pack.guaranteed)} garanti")
                .style.color = pack.guaranteed == Rarity.Common ? Soft : Readable(pack.guaranteed);
            Text(middle, "packs-chance", "Légendaire : " + Percent(PackRules.LegendaryChance(pack, forced)), "pack-chance-" + pack.id);
            var right = Box(card, "packs-right");
            var price = Text(right, "packs-price", free ? "GRATUIT" : pack.price + " CR", "pack-price-" + pack.id);
            if (free) price.style.color = Green;
            string note = free && save.packs.bossPacks > 1 && pack.id == Cfg.bossPack ? $"{save.packs.bossPacks} en attente"
                : free ? "" : pack.id == Cfg.dailyPack ? "1 gratuit par jour" : pack.id == Cfg.bossPack ? "Gratuit : bats un Boss" : "";
            if (note != "") Text(right, "packs-note", note);
            return card;
        }

        /// Couleur de rareté éclaircie : lisible sur le verre sombre.
        static Color Readable(Rarity r) => Color.Lerp(ShopTiles.RarityColor(r), Color.white, r == Rarity.Legendary ? 0.1f : 0.4f);

        public static string Percent(double chance)
        {
            double p = chance * 100;
            string text = p >= 99.995 ? "100" : p >= 10 ? Math.Round(p, 1).ToString("0.#", CultureInfo.InvariantCulture) : Math.Round(p, 2).ToString("0.##", CultureInfo.InvariantCulture);
            return text.Replace('.', ',') + " %";
        }

        // --- Fenêtre des chances : mêmes calculs que le tirage
        void ShowOdds(bool on)
        {
            if (odds == null) return;
            odds.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            if (on) { odds.BringToFront(); RenderOdds(); }
        }

        void RenderOdds()
        {
            var save = meta.Data;
            bool forced = PackRules.Forced(Cfg, save);
            oddsTable.Clear();
            void Line(string name, Color color, Func<PackDef, string> cell, bool header = false)
            {
                var row = Box(oddsTable, "packs-odds-row");
                var first = Text(row, "packs-cell", name); first.AddToClassList("packs-cell-first"); first.style.color = color;
                foreach (var pack in Cfg.packs)
                    Text(row, "packs-cell", cell(pack), header ? null : $"odds-{pack.id}-{name}").style.color = header ? Color.white : color;
            }
            Line("Au moins un cadeau…", Soft, p => p.displayName.ToUpperInvariant(), true);
            foreach (Rarity r in new[] { Rarity.Common, Rarity.Rare, Rarity.Epic, Rarity.Legendary })
                Line(ShopTiles.RarityName(r), r == Rarity.Common ? Soft : Readable(r), p => Percent(PackRules.Chance(Cfg, p, r, forced)));
            Line("dont Jackpot", Readable(Rarity.Legendary), p => Percent(PackRules.JackpotChance(Cfg, db, save, p, forced)));
            void Note(string text) => Text(oddsTable, "packs-odds-note", text);
            Note("Jackpot : un personnage ou l'Aeterna, compris dans la chance de légendaire.");
            Note("Commun : crédits et consommables. Rare et plus : masques, costumes, boosts et couleurs. Or, Néon et Lave n'existent que dans les packs.");
            Note(forced ? "Ce pack contient un légendaire : tu as ouvert 19 packs sans en avoir.".Replace("19", (Cfg.pityPacks - 1).ToString())
                : $"Un légendaire est garanti dans {PackRules.UntilForced(Cfg, save)} packs au plus tard. Tous les packs comptent.");
            string full = "";
            foreach (Rarity r in new[] { Rarity.Rare, Rarity.Epic, Rarity.Legendary }) if (PackRules.Complete(Cfg, db, save, r)) full += (full == "" ? "" : ", ") + ShopTiles.RarityName(r);
            Note(full == "" ? "Jamais de doublon." : $"Tu as déjà tout en {full} : tu reçois des crédits à la place.");
        }

        // --- Ouverture
        bool CanAgain(string id) => PackRules.FreeReady(meta.Data, Cfg, id, PackCatalog.Today) || meta.Data.money >= Cfg.Find(id).price;

        void Open(string packId)
        {
            var save = meta.Data;
            bool free = PackRules.FreeReady(save, Cfg, packId, PackCatalog.Today);
            // Payé, tiré, donné et enregistré avant la première image : fermer le jeu ne perd rien et ne retire rien.
            if (PackRules.Open(save, Cfg, db, packId, free, PackCatalog.Today, rng) == null) return;
            meta.Persist();
            selectedId = packId;
            ShowPending(true);
            Changed?.Invoke();
        }

        /// Rejoue le résultat en attente avec son animation (photos).
        public void Preview() => ShowPending(true);

        void ShowPending(bool animated)
        {
            var result = meta.Data.packs.pending;
            if (result == null || result.gifts == null || result.gifts.Count == 0) { Dismiss(); return; }
            var best = Rarity.Common;
            foreach (var g in result.gifts) if (g.rarity > best) best = g.rarity;
            var color = ShopTiles.RarityColor(best);
            revealed = false;
            word.text = PackRules.IsJackpot(result.gifts[result.gifts.Count - 1].kind) ? "JACKPOT !" : "LÉGENDAIRE";
            title.text = "";
            cards.Clear();
            for (int i = 0; i < result.gifts.Count; i++) AddGift(result.gifts[i], i, result.gifts.Count);
            credits.text = "";
            finish.style.visibility = again.style.visibility = Visibility.Hidden;
            overlay.style.display = DisplayStyle.Flex; overlay.BringToFront();
            Hush(true);
            if (animated) stage.Open(result.pack, result.gifts, color, db, meta.Data);
            else stage.ShowResult(result.pack, result.gifts, color, db, meta.Data);
            FitSafeArea();
            RefreshReveal();
        }

        void AddGift(PackGift gift, int index, int count)
        {
            float center = count == 3 ? new[] { 20f, 80f, 50f }[index] : 100f * (index + 1) / (count + 1); // mêmes places que PackStage
            var card = Box(cards, "packs-gift"); card.name = "gift-" + index;
            card.style.left = Length.Percent(center); card.style.opacity = 0f;
            var color = ShopTiles.RarityColor(gift.rarity); bool legendary = gift.rarity == Rarity.Legendary;
            var tag = Text(card, "packs-tag", PackRules.IsJackpot(gift.kind) ? "JACKPOT !" : ShopTiles.RarityName(gift.rarity).ToUpperInvariant(), "gift-rarity-" + index);
            tag.style.color = legendary ? Ink : Color.white; tag.style.backgroundColor = legendary ? color : Color.Lerp(color, Color.black, 0.3f);
            Text(card, "packs-gift-name", PackCatalog.NameOf(db, gift), "gift-name-" + index);
            Text(card, "packs-gift-kind", PackCatalog.KindOf(db, gift));
            if (!PackRules.CanEquip(gift)) return;
            var equip = new HubCard { name = "gift-equip-" + index, Cut = 12f, Quiet = true, userData = gift };
            equip.AddToClassList("packs-button"); equip.AddToClassList("packs-equip");
            Text(equip, "packs-button-label", "ÉQUIPER");
            equip.style.visibility = Visibility.Hidden;
            equip.clicked += () =>
            {
                if (!PackRules.Equip(meta.Data, db, gift)) return;
                meta.Persist();
                Equipped?.Invoke();
                Changed?.Invoke();
                RefreshEquip();
            };
            card.Add(equip);
        }

        void RefreshEquip()
        {
            cards.Query<Button>().ForEach(b =>
            {
                bool worn = PackRules.Equipped(meta.Data, db, (PackGift)b.userData);
                b.Q<Label>().text = worn ? "✓ ÉQUIPÉ" : "ÉQUIPER";
                b.SetEnabled(!worn);
                b.style.visibility = Visibility.Visible;
            });
        }

        void RefreshReveal()
        {
            for (int i = 0; i < cards.childCount; i++)
            {
                float t = stage.Elapsed - stage.SettledAt(i);
                cards[i].style.opacity = stage.Elapsed < 0f ? 1f : Mathf.Clamp01(t / 0.25f) * (1f - stage.Dim);
            }
            float say = stage.Word;
            word.style.opacity = say;
            word.style.scale = new Scale(Vector2.one * Mathf.Lerp(1.6f, 1f, say));
            if (revealed || stage.Opening) return;
            revealed = true;
            title.text = "PACK " + Cfg.Find(meta.Data.packs.pending.pack)?.displayName.ToUpperInvariant();
            credits.text = $"{meta.Data.money} CR";
            finish.style.visibility = Visibility.Visible;
            var pack = Cfg.Find(meta.Data.packs.pending.pack);
            again.style.visibility = pack != null ? Visibility.Visible : Visibility.Hidden;
            if (pack != null) SetOpen(again, againLabel, pack, meta.Data, "OUVRIR ENCORE");
            RefreshEquip();
        }

        void Finish() { if (!revealed) return; Dismiss(); Changed?.Invoke(); }

        /// Le joueur a vu ses cadeaux : le prochain pack peut s'ouvrir.
        void Dismiss()
        {
            meta.Data.packs.pending = null;
            meta.Persist();
            HideOverlay();
        }

        void HideOverlay()
        {
            overlay.style.display = DisplayStyle.None;
            cards.Clear();
            Hush(false);
            stage.Clear();
            if (visible) ShowRow(true);
        }

        /// Pendant l'ouverture, le reste de la boutique s'efface.
        void Hush(bool on)
        {
            foreach (var name in new[] { "shop-topbar", "shop-rail", "shop-content" })
            {
                var e = shop.Q(name);
                if (e != null) e.style.display = on ? new StyleEnum<DisplayStyle>(DisplayStyle.None) : new StyleEnum<DisplayStyle>(StyleKeyword.Null);
            }
        }

        // --- Image par image
        public void Tick()
        {
            if (!visible) return;
            FitSafeArea();
            stage.Tick(FilmStep > 0f ? FilmStep : Time.unscaledDeltaTime);
            if (Showing) RefreshReveal();
            else ShowRow(false);
        }

        /// Encoche et coins arrondis : le panneau, la fenêtre des chances et l'ouverture restent dans la zone sûre.
        void FitSafeArea()
        {
            var size = shop.panel != null ? shop.panel.visualTree.layout.size : Vector2.zero;
            if (!(size.x > 1f) || Screen.width < 1) return;
            var now = HomeController.SafeInsets(Screen.safeArea, new Vector2(Screen.width, Screen.height), size);
            if (now == insets) return;
            insets = now;
            side.style.right = now.z; side.style.bottom = now.w;
            overlay.style.bottom = now.w;
            odds.style.paddingLeft = now.x; odds.style.paddingRight = now.z; odds.style.paddingBottom = now.w; odds.style.paddingTop = now.y;
            title.style.marginTop = 26 + now.y; credits.style.top = 36 + now.y; credits.style.right = 40 + now.z;
        }

        void ShowRow(bool snap)
        {
            float width = shop.panel != null ? shop.panel.visualTree.worldBound.width : 0f;
            if (!(width > 1f) || Showing || !(side.worldBound.width > 1f)) return;
            stage.ShowRow(Cfg.packs, Current.id, page.worldBound.xMin / width, side.worldBound.xMin / width, snap);
        }

        void Play(string sound)
        {
            // L'accueil n'a pas de sons : on y pose ceux du jeu, au volume réglé par le joueur.
            if (AudioKit.Instance == null) new GameObject("AudioKit").AddComponent<AudioKit>().SetVolume(meta.Data.settings.volume);
            if (meta.Data.settings.vibration && sound == "legend") Haptics.Buzz(180);
            if (meta.Data.settings.vibration && sound == "jackpot") Haptics.Buzz(400);
            AudioKit.Instance.Play(sound, sound == "ram" ? 0.7f : sound == "reload" ? 0.5f : 1f);
        }
    }
}
