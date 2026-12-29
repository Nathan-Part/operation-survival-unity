using System.Linq;
using Game.Data;
using Game.Data.Rules;
using Game.Data.Save;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Runtime
{
    /// Rendu + actions de l'onglet Personnage de la boutique (Task 12) : délégué par
    /// ShopScreenController comme ShopWeaponsTab (Task 11) — parité web `renderShop` branche
    /// `shopTab==='player'` (main.js:1501-1520) + upgrades joueur `upgRow2`/`PLAYER_UPGRADE_SPECS`
    /// (main.js:1441-1446, 3548-3551).
    ///
    /// Différence clé avec l'onglet Armes : pas de pivot 3D dédié — le perso prévisualisé est
    /// affiché directement sur `LobbyCharacterStage` (le même GameObject que le lobby, comme
    /// demandé par la tâche : "essai visuel" façon web, PAS le perso réellement équipé tant que
    /// "Équiper" n'a pas été cliqué). ShopScreenController.Close() se charge de remettre le stage
    /// sur le perso réellement équipé à la fermeture de la boutique, quel que soit l'onglet actif.
    ///
    /// Les upgrades joueur (Vie/Régén/Vitesse) sont globales au compte (pas par personnage —
    /// `ShopRules.PlayerUpgradeLevel(save, stat)`, confirmé indépendant par personnage ET par
    /// stat via `save.playerUpgrades["health"|"regen"|"speed"]`) : le bouton "★ Améliorer" est
    /// donc toujours visible, jamais masqué par la possession du perso actuellement parcouru
    /// (contrairement à l'onglet Armes où "Améliorer" n'a de sens que pour une arme possédée) —
    /// parité web l.1516 : pas de condition `owned` sur le bouton ameliorer côté perso.
    public class ShopCharacterTab
    {
        readonly GameDatabase db;
        readonly MetaProgress meta;
        readonly LobbyCharacterStage stage;

        VisualElement content;
        Label cname, rarityBadge, cdesc;
        VisualElement statHealthFill, statRegenFill, statSpeedFill;
        VisualElement statResistFill, statJumpFill;
        Label statResistValue, statJumpValue;
        Label statHealthValue, statRegenValue, statSpeedValue;
        VisualElement upgradesContainer;
        Button ameliorerButton, buyButton, equipButton;
        Label equippedBadge;
        ScrollView carousel;
        ShopPaintBar paintBar;

        string heroCharacterId;
        bool ameliorerOpen;

        public ShopCharacterTab(GameDatabase database, MetaProgress metaProgress, LobbyCharacterStage lobbyStage)
        {
            db = database;
            meta = metaProgress;
            stage = lobbyStage;
        }

        public void Wire(VisualElement tabContent)
        {
            content = tabContent;
            if (content == null) return;

            cname = content.Q<Label>("shop-cname");
            rarityBadge = content.Q<Label>("shop-crarity-badge");
            cdesc = content.Q<Label>("shop-cdesc");

            statHealthFill = content.Q<VisualElement>("stat-chealth-fill");
            statRegenFill = content.Q<VisualElement>("stat-cregen-fill");
            statSpeedFill = content.Q<VisualElement>("stat-cspeed-fill");
            statHealthValue = content.Q<Label>("stat-chealth-value");
            statRegenValue = content.Q<Label>("stat-cregen-value");
            statSpeedValue = content.Q<Label>("stat-cspeed-value");

            upgradesContainer = content.Q<VisualElement>("shop-cupgrades");
            (statResistFill, statResistValue) = AddStat("RÉSISTANCE", "stat-cresist");
            (statJumpFill, statJumpValue) = AddStat("SAUT", "stat-cjump");
            // Deux colonnes : cinq statistiques dans la hauteur de trois, le personnage reste visible.
            var columns = new VisualElement { style = { flexDirection = FlexDirection.Row, flexWrap = Wrap.Wrap, justifyContent = Justify.SpaceBetween } };
            var panel = upgradesContainer.parent;
            foreach (var row in panel.Children().Where(c => c.ClassListContains("stat-row")).ToList()) { row.style.width = Length.Percent(48f); columns.Add(row); }
            panel.Insert(panel.IndexOf(upgradesContainer), columns);
            ameliorerButton = content.Q<Button>("shop-cameliorer");
            buyButton = content.Q<Button>("shop-cbuy");
            equipButton = content.Q<Button>("shop-cequip");
            equippedBadge = content.Q<Label>("shop-cequipped-badge");
            carousel = content.Q<ScrollView>("shop-char-carousel");
            // Playtest 2026-07-10 soir : pas de carrousel sur l'onglet Personnages (parité
            // shop-perso.png — le trio 3D + les flèches suffisent), le bloc stats descend en bas.
            var bottombar = content.Q<VisualElement>("shop-char-bottombar");
            if (bottombar != null) bottombar.style.display = DisplayStyle.None;

            ameliorerButton.clicked += () => { ameliorerOpen = !ameliorerOpen; Render(); };
            buyButton.clicked += () =>
            {
                var c = FindCharacter(heroCharacterId);
                if (c == null || meta?.Data == null) return;
                if (ShopRules.BuyCharacter(meta.Data, c.id, c.price)) { meta.Persist(); Render(); }
            };
            equipButton.clicked += () =>
            {
                if (heroCharacterId == null || meta?.Data == null) return;
                if (ShopRules.SelectCharacter(meta.Data, heroCharacterId)) { meta.Persist(); Render(); }
            };

            paintBar = new ShopPaintBar(db, meta, db.economyConfig != null ? db.economyConfig.characterPaintPrice : 0, "OBTIENS D'ABORD LE PERSO",
                paintId => stage?.PreviewPaint(paintId));
            paintBar.Changed += () => Changed?.Invoke();
            paintBar.Wire(content.Q<VisualElement>("shop-cpaint"));

            SelectByEquipped();
        }

        /// Même ligne que celles de ShopPanel.uxml, ajoutée après la vitesse.
        (VisualElement, Label) AddStat(string label, string name)
        {
            var row = new VisualElement(); row.AddToClassList("stat-row");
            var title = new Label(label); title.AddToClassList("stat-label");
            var bar = new VisualElement(); bar.AddToClassList("stat-bar");
            var fill = new VisualElement { name = name + "-fill" }; fill.AddToClassList("stat-bar-fill");
            var value = new Label { name = name + "-value" }; value.AddToClassList("stat-value-shop");
            bar.Add(fill); row.Add(title); row.Add(bar); row.Add(value);
            upgradesContainer.parent.Insert(upgradesContainer.parent.IndexOf(upgradesContainer), row);
            return (fill, value);
        }

        /// Achat ou équipement d'une couleur : la boutique redessine aussi les crédits.
        public event System.Action Changed;

        CharacterData FindCharacter(string id) => System.Array.Find(db.characters, c => c != null && c.id == id);

        string EquippedId(SaveData save) => !string.IsNullOrEmpty(save?.selectedCharacterId)
            ? save.selectedCharacterId
            : (db.characters.Length > 0 ? db.characters[0].id : null);

        /// Point d'entrée à chaque activation de l'onglet (pas seulement au premier Wire()) : repart
        /// toujours du perso réellement équipé, jamais d'un aperçu laissé par la visite précédente
        /// — parité web (switchTab, main.js:1426 : `setShopChar` rejoué à chaque entrée sur l'onglet).
        public void SelectByEquipped()
        {
            var save = meta?.Data;
            paintBar?.Reset(); // oublie une couleur seulement essayée
            string equipped = EquippedId(save);
            int index = System.Array.FindIndex(db.characters, c => c != null && c.id == equipped);
            SelectCharacter(index < 0 ? 0 : index);
        }

        // web: setShopChar (implicite via shopCharIndex) — index avec wraparound, reset shopAmeliorerOpen.
        public void SelectCharacter(int index)
        {
            if (db.characters.Length == 0) { heroCharacterId = null; Render(); return; }
            int n = db.characters.Length;
            index = ((index % n) + n) % n;
            heroCharacterId = db.characters[index]?.id;
            ameliorerOpen = false;
            // Essai visuel immédiat (perso lobby, pas encore équipé tant que "Équiper" n'est pas cliqué).
            if (stage != null && heroCharacterId != null)
            {
                stage.ShowCharacter(heroCharacterId);
                // Trio 3D (point 9, parité shop-perso.png) : voisin précédent à gauche, suivant à droite.
                stage.ShowNeighbors(db.characters[((index - 1) % n + n) % n], db.characters[(index + 1) % n]);
            }
            Render();
        }

        public void Prev() => SelectCharacter(CurrentIndex() - 1);
        public void Next() => SelectCharacter(CurrentIndex() + 1);

        int CurrentIndex()
        {
            int idx = System.Array.FindIndex(db.characters, c => c != null && c.id == heroCharacterId);
            return idx < 0 ? 0 : idx;
        }

        public void Render()
        {
            var save = meta?.Data;
            if (save == null || content == null || db.characters.Length == 0) return;

            var c = FindCharacter(heroCharacterId) ?? db.characters.FirstOrDefault(x => x != null);
            if (c == null)
            {
                cname.text = "—"; cdesc.text = ""; rarityBadge.text = "";
                carousel.Clear();
                return;
            }
            heroCharacterId = c.id;

            bool owned = save.ownedCharacters.Contains(c.id);
            bool equipped = EquippedId(save) == c.id;

            cname.text = c.displayName.ToUpperInvariant(); // parité shop-perso.png : titres en capitales
            rarityBadge.text = RarityName(c.rarity).ToUpperInvariant();
            ApplyRarityClass(rarityBadge, c.rarity);
            cdesc.text = c.desc;

            // web: statBar('Vie', c.base.health/250*100, ...) etc. (main.js:1510) — le web utilise des
            // dénominateurs fixes ; la tâche demande explicitement une normalisation sur le max du
            // catalogue (3 persos) plutôt que ces constantes web arbitraires (simplification assumée,
            // documentée dans le rapport de tâche).
            float maxHealth = db.characters.Where(x => x != null).Select(x => x.baseHealth).DefaultIfEmpty(1f).Max();
            float maxRegen = db.characters.Where(x => x != null).Select(x => x.baseRegen).DefaultIfEmpty(1f).Max();
            float maxSpeed = db.characters.Where(x => x != null).Select(x => x.baseSpeed).DefaultIfEmpty(1f).Max();
            if (maxHealth <= 0f) maxHealth = 1f;
            if (maxRegen <= 0f) maxRegen = 1f;
            if (maxSpeed <= 0f) maxSpeed = 1f;

            SetBar(statHealthFill, statHealthValue, c.baseHealth / maxHealth, Mathf.RoundToInt(c.baseHealth).ToString());
            SetBar(statRegenFill, statRegenValue, c.baseRegen / maxRegen, Mathf.RoundToInt(c.baseRegen).ToString());
            SetBar(statSpeedFill, statSpeedValue, c.baseSpeed / maxSpeed, $"{c.baseSpeed:F2}×");
            var own = GearRules.Hero(GearCatalog.Config, c.id)?.stats ?? new GearStats();
            float maxResist = Mathf.Max(0.01f, db.characters.Max(x => GearRules.Hero(GearCatalog.Config, x.id)?.stats.resistance ?? 0f));
            float maxJump = 1f + db.characters.Max(x => GearRules.Hero(GearCatalog.Config, x.id)?.stats.jump ?? 0f);
            SetBar(statResistFill, statResistValue, own.resistance / maxResist, $"{Mathf.RoundToInt(own.resistance * 100f)} %");
            SetBar(statJumpFill, statJumpValue, (1f + own.jump) / maxJump, $"{1f + own.jump:F2}×");

            // Pas de condition `owned` ici (voir commentaire de tête de classe) : les upgrades
            // joueur sont globales au compte, pas au perso actuellement parcouru dans le carrousel.
            ameliorerButton.text = ameliorerOpen ? "★ AMÉLIORER ▲" : "★ AMÉLIORER";
            equippedBadge.style.display = equipped ? DisplayStyle.Flex : DisplayStyle.None;
            equipButton.style.display = (owned && !equipped) ? DisplayStyle.Flex : DisplayStyle.None;
            buyButton.style.display = owned ? DisplayStyle.None : DisplayStyle.Flex;
            if (!owned)
            {
                buyButton.text = $"ACHETER · {c.price} CR"; // pas de 🪙 : emoji non rendu par Barlow
                buyButton.SetEnabled(save.money >= c.price); // web l.1519 : disabled si save.money < price
            }

            upgradesContainer.style.display = ameliorerOpen ? DisplayStyle.Flex : DisplayStyle.None;
            if (ameliorerOpen) RenderUpgradeRows(save);

            RenderCarousel(c.id);
            paintBar?.Show(c.id);
        }

        static void SetBar(VisualElement fill, Label value, float normalized, string text)
        {
            fill.style.width = new Length(Mathf.Clamp(normalized * 100f, 0f, 100f), LengthUnit.Percent);
            value.text = text;
        }

        // web: upgRow2 (main.js:1441-1446) + PLAYER_UPGRADE_SPECS (main.js:3548-3551) — 3 lignes
        // GENUINEMENT indépendantes par stat. Visuel pastilles+prix partagé avec l'onglet Armes
        // (UpgradeRowUi, parité amelioration.png) ; l'effet par niveau (« +20 », « +6% ») est
        // intégré au libellé, comme l'upgRow2 web.
        void RenderUpgradeRows(SaveData save)
        {
            upgradesContainer.Clear();
            if (db.upgradeConfig == null) return;

            foreach (var spec in db.upgradeConfig.playerUpgrades)
            {
                if (spec == null) continue;
                var statKey = spec.statKey; // captures locales (évite la variable de boucle partagée)
                var baseCost = spec.baseCost;
                var maxLevel = spec.maxLevel;
                int level = ShopRules.PlayerUpgradeLevel(save, statKey);
                int cost = ShopRules.NextPlayerUpgradeCost(save, statKey, baseCost);

                upgradesContainer.Add(UpgradeRowUi.BuildRow($"{spec.displayName} ({EffectText(spec)})",
                    level, maxLevel, cost, save.money >= cost, () =>
                    {
                        if (ShopRules.BuyPlayerUpgrade(save, statKey, baseCost, maxLevel))
                        {
                            meta.Persist();
                            Render();
                        }
                    }));
            }
        }

        // web: perLevel additif pour Vie/Régén (main.js:3623-3624 : + perLevel*level), multiplicatif
        // pour Vitesse (main.js:3625 : speedMult = base × (1 + perLevel*level)) — donc affiché en %
        // pour la vitesse (comme les boosts stat, main.js:1526 : `+${round(bonus*100)}% Vit.`).
        static string EffectText(PlayerUpgradeSpec spec) => spec.statKey == "speed"
            ? $"+{Mathf.RoundToInt(spec.perLevel * 100f)}%"
            : $"+{Mathf.RoundToInt(spec.perLevel)}";

        // web: carrousel perso (#25) — carte icône (nom + vignette + cadenas si non possédé), pas de
        // rating ★ (les upgrades joueur sont globales au compte, pas par personnage, voir plus haut :
        // contrairement au carrousel d'armes, une carte perso n'a pas de "niveau" propre à afficher).
        void RenderCarousel(string heroId)
        {
            carousel.Clear();
            var save = meta.Data;

            foreach (var candidate in db.characters)
            {
                if (candidate == null) continue;
                bool active = candidate.id == heroId;
                bool owned = save.ownedCharacters.Contains(candidate.id);

                var card = new Button();
                card.AddToClassList("wcard");
                card.EnableInClassList("active", active);
                card.EnableInClassList("owned", owned);
                // Parite shop-perso.png : le perso selectionne est en pleine taille/opacite, les
                // voisins sont estompes (pas de nouveau rendu 3D cote a cote, cf. plan Task 7).
                card.style.opacity = active ? 1f : 0.45f;
                card.style.scale = new Scale(active ? Vector3.one : new Vector3(0.85f, 0.85f, 1f));

                var top = new VisualElement(); top.AddToClassList("wcard-top");
                var name = new Label(candidate.displayName.ToUpperInvariant()); name.AddToClassList("wcard-name");
                top.Add(name);
                card.Add(top);

                var thumb = new VisualElement(); thumb.AddToClassList("wcard-thumb");
                var sprite = candidate.ResolveIcon(db.placeholders);
                if (sprite != null)
                {
                    var img = new Image { sprite = sprite };
                    img.AddToClassList("thumb-img");
                    thumb.Add(img);
                }
                else
                {
                    // Glyphe vectoriel teinté par rareté (les emojis 🧍/🔒 ne se rendent pas avec Barlow).
                    thumb.Add(Game.Runtime.UI.Tactical.TacticalIcon.Create(
                        Game.Runtime.UI.Tactical.TacticalIconType.Person, RarityColor(candidate.rarity), 44f));
                }
                card.Add(thumb);

                var foot = new VisualElement(); foot.AddToClassList("wcard-foot");
                if (!owned)
                {
                    foot.Add(Game.Runtime.UI.Tactical.TacticalIcon.Create(
                        Game.Runtime.UI.Tactical.TacticalIconType.Lock, new Color(0.6f, 0.63f, 0.7f), 14f));
                }
                card.Add(foot);

                var capturedId = candidate.id; // capture locale
                card.clicked += () =>
                {
                    int idx = System.Array.FindIndex(db.characters, x => x != null && x.id == capturedId);
                    if (idx >= 0) SelectCharacter(idx);
                };

                carousel.Add(card);
            }
        }

        // web: RARITIES (main.js:82-87) — mêmes noms français que ShopWeaponsTab (dupliqué ici :
        // classe indépendante, même convention que Task 11).
        static string RarityName(Rarity r) => r switch
        {
            Rarity.Common => "Commun",
            Rarity.Rare => "Rare",
            Rarity.Epic => "Épique",
            Rarity.Legendary => "Légendaire",
            _ => "Commun",
        };

        static void ApplyRarityClass(Label label, Rarity r)
        {
            label.RemoveFromClassList("rarity-common");
            label.RemoveFromClassList("rarity-rare");
            label.RemoveFromClassList("rarity-epic");
            label.RemoveFromClassList("rarity-legendary");
            label.AddToClassList(r switch
            {
                Rarity.Common => "rarity-common",
                Rarity.Rare => "rarity-rare",
                Rarity.Epic => "rarity-epic",
                Rarity.Legendary => "rarity-legendary",
                _ => "rarity-common",
            });
        }

        // web: RARITIES[key].color (main.js:83-86) — même table que ShopWeaponsTab (classe indépendante).
        static Color RarityColor(Rarity r) => r switch
        {
            Rarity.Common => new Color(0.604f, 0.639f, 0.698f),
            Rarity.Rare => new Color(0.310f, 0.616f, 1f),
            Rarity.Epic => new Color(0.690f, 0.400f, 1f),
            Rarity.Legendary => new Color(1f, 0.690f, 0.180f),
            _ => new Color(0.604f, 0.639f, 0.698f),
        };
    }
}
