using System;
using System.Collections.Generic;
using Game.Data;
using Game.Data.Rules;
using Game.Runtime.UI.Tactical;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Game.Runtime
{
    /// Contrôleur racine du lobby (premier UI Toolkit du projet) : rend l'accueil depuis
    /// GameDatabase/MetaProgress (jamais de mutation directe de SaveData), navigation des
    /// panneaux (boutique/loadout/map/réglages/comment-jouer, encore vides à ce stade — Tasks
    /// 8-15), sélecteur de perso 3D (persos possédés uniquement), raccourcis clavier lobby
    /// (parité web : ←/→ ou A/D change de perso, Entrée/Espace déploie, Échap ferme le panneau).
    [RequireComponent(typeof(UIDocument))]
    public class HomeController : MonoBehaviour
    {
        // [SerializeField] : assignés par HomeSceneBuilder à l'édition et doivent survivre à la
        // sérialisation de la scène — le Play Mode recharge le domaine et réinstancie la scène
        // depuis le disque, donc tout câblage fait en édition (dont l'appel Init() du builder)
        // est perdu pour l'instance réelle ; Start() doit rejouer le câblage UI à partir de ces
        // références sérialisées (cf. WireUi()).
        [SerializeField] GameDatabase db;
        [SerializeField] MetaProgress meta;
        [SerializeField] LobbyCharacterStage stage;
        [SerializeField] GameLauncher launcher;
        [SerializeField] SettingsPanelController settingsPanel;
        [SerializeField] MapPanelController mapPanel;
        [SerializeField] LoadoutPanelController loadoutPanel;
        [SerializeField] ShopScreenController shopScreen;

        bool wired;

        VisualElement root;

        Label rankLabel, creditsChip, charName, shopOffer, contractsSub, difficultyValue, mapName;
        VisualElement rankBarFill, portrait, armoryPicture, shopPicture, contractsPicture, streakPictures;
        HubCard mapCard;
        Button charPrev, charNext;

        HomeStudio studio;
        HomeBoards boards;

        readonly Dictionary<string, VisualElement> panels = new Dictionary<string, VisualElement>();
        string activePanel;

        CharacterData[] ownedCharacters = Array.Empty<CharacterData>();

        InputActionMap map;
        InputAction leftAction, rightAction, deployAction, closeAction;

        /// N'assigne QUE les références (pas de câblage ici) : appelée par HomeSceneBuilder à
        /// l'édition, où les MonoBehaviours ne reçoivent ni Awake ni Start tant qu'on n'est pas en
        /// Play Mode. Si WireUi() créait des GameObjects (perso 3D) dès cet appel, ils seraient
        /// sérialisés tels quels dans la scène puis dupliqués par le vrai câblage runtime (Start())
        /// au Play Mode suivant — d'où la séparation stricte affectation (Init) / câblage (Start).
        public void Init(GameDatabase database, MetaProgress metaProgress, LobbyCharacterStage characterStage, GameLauncher gameLauncher, SettingsPanelController settingsPanelController, MapPanelController mapPanelController, LoadoutPanelController loadoutPanelController, ShopScreenController shopScreenController)
        {
            db = database;
            meta = metaProgress;
            stage = characterStage;
            launcher = gameLauncher;
            settingsPanel = settingsPanelController;
            mapPanel = mapPanelController;
            loadoutPanel = loadoutPanelController;
            shopScreen = shopScreenController;
        }

        void Start()
        {
            if (!wired && db != null && meta != null) WireUi();
        }

        void WireUi()
        {
            if (wired) return;
            wired = true;

            if (meta.Data == null) meta.LoadOrCreate(); // web: chargement de save au boot du lobby

            var document = GetComponent<UIDocument>();
            root = document.rootVisualElement;

            // Formes dessinées (HubCard) AVANT les recherches par nom : l'élément de remplacement garde le même nom.
            new HubCard { Quiet = true, Cut = 12f, Inset = Corners(0, 0, 0, 0, 36, 0, 0, 0) }.Replace<HubCard>(root, "player-card");
            foreach (var quiet in new[] { "credits-card", "settings-button", "quests-button", "difficulty-button", "howto-button", "scores-button", "trophies-button" })
                new HubCard { Quiet = true, Cut = 14f }.Replace<HubCard>(root, quiet);
            // Légère perspective : les cartes s'ouvrent vers le héros.
            new HubCard { Inset = Corners(10, 0, 0, 22, 4, 0, 0, 6) }.Replace<HubCard>(root, "tile-armory");
            new HubCard { Inset = Corners(6, 0, 4, 12, 8, 2, 0, 4) }.Replace<HubCard>(root, "tile-loadout");
            new HubCard { Inset = Corners(2, 2, 12, 6, 12, 6, 0, 0) }.Replace<HubCard>(root, "tile-training");
            mapCard = new HubCard { Inset = Corners(0, 4, 10, 0, 10, 16, 6, 0) }.Replace<HubCard>(root, "tile-map");
            new HubCard { Cut = 34f, Shelf = 0.61f, Inset = Corners(34, 20, 0, 0, 40, 0, 0, 12) }.Replace<HubCard>(root, "tile-shop");
            new HubCard { Inset = Corners(2, 0, 0, 12, 6, 0, 0, 16) }.Replace<HubCard>(root, "tile-contracts");
            new HubPlayButton().Replace<HubPlayButton>(root, "deploy-button");

            var packs = new Label { name = "packs-badge", pickingMode = PickingMode.Ignore }; // un pack gratuit attend
            packs.AddToClassList("hub-badge"); packs.AddToClassList("hidden");
            root.Q("tile-shop").Add(packs);

            // Icônes vectorielles (les emojis ne se rendent pas avec Barlow).
            var gold = new Color(1f, 0.80f, 0.30f);
            TacticalIcon.Mount(root, "rank-icon", TacticalIconType.Chevrons, gold);
            TacticalIcon.Mount(root, "credits-plus", TacticalIconType.Plus);
            TacticalIcon.Mount(root, "settings-icon", TacticalIconType.Gear);
            TacticalIcon.Mount(root, "tile-armory-icon", TacticalIconType.Pistol);
            TacticalIcon.Mount(root, "tile-loadout-icon", TacticalIconType.Crosshair);
            TacticalIcon.Mount(root, "tile-training-icon", TacticalIconType.Runner);
            TacticalIcon.Mount(root, "tile-map-icon", TacticalIconType.Pin);
            TacticalIcon.Mount(root, "tile-shop-icon", TacticalIconType.Cart);
            TacticalIcon.Mount(root, "tile-contracts-icon", TacticalIconType.Calendar, gold);
            TacticalIcon.Mount(root, "quests-icon", TacticalIconType.Clipboard);
            TacticalIcon.Mount(root, "scores-icon", TacticalIconType.Podium);
            TacticalIcon.Mount(root, "trophies-icon", TacticalIconType.Cup);
            TacticalIcon.Mount(root, "deploy-icon", TacticalIconType.Play, new Color(0.165f, 0.082f, 0.012f));

            rankLabel = root.Q<Label>("rank-label");
            rankBarFill = root.Q<VisualElement>("rank-bar-fill");
            creditsChip = root.Q<Label>("credits-chip");
            charName = root.Q<Label>("char-name");
            shopOffer = root.Q<Label>("shop-offer");
            contractsSub = root.Q<Label>("contracts-sub");
            difficultyValue = root.Q<Label>("difficulty-value");
            mapName = root.Q<Label>("map-name");
            portrait = root.Q<VisualElement>("player-portrait");
            armoryPicture = root.Q<VisualElement>("armory-picture");
            shopPicture = root.Q<VisualElement>("shop-picture");
            contractsPicture = root.Q<VisualElement>("contracts-picture");
            streakPictures = root.Q<VisualElement>("streak-pictures");
            charPrev = root.Q<Button>("char-prev");
            charNext = root.Q<Button>("char-next");
            charPrev.Add(ArrowIcon(TacticalIconType.Left));
            charNext.Add(ArrowIcon(TacticalIconType.Right));
            var targets = new HubTargets();
            targets.StretchToParentSize();
            root.Q<VisualElement>("training-picture").Add(targets);

            studio = HomeStudio.Create(db);
            studio.PortraitReady += texture => SetPicture(portrait, texture);
            studio.Lost += RenderLobby;
            boards = new HomeBoards(db, root, CloseActivePanel);

            // "shop" n'est PAS dans ce dict : ShopScreenController possède son propre cycle
            // Open()/Close()/Render() (rail d'onglets, topbar) — voir le cas particulier dans
            // OpenPanel/CloseActivePanel ci-dessous, plutôt qu'un simple toggle de classe "hidden".
            panels["loadout"] = root.Q<VisualElement>("loadout-panel");
            panels["map"] = root.Q<VisualElement>("map-panel");
            panels["settings"] = root.Q<VisualElement>("settings-panel");
            panels["howto"] = root.Q<VisualElement>("howto-panel");

            panels["quests"] = root.Q<VisualElement>("quests-panel");
            panels["achievements"] = root.Q<VisualElement>("achievements-panel");
            panels["scores"] = root.Q<VisualElement>("scores-panel");

            void On(string button, Action action) => root.Q<Button>(button).clicked += action;
            charPrev.clicked += () => ChangeCharacter(-1);
            charNext.clicked += () => ChangeCharacter(1);
            On("settings-button", () => OpenPanel("settings"));
            On("difficulty-button", () => OpenPanel("settings"));
            On("howto-button", () => OpenPanel("howto"));
            On("tile-loadout", () => OpenPanel("loadout"));
            On("tile-map", () => OpenPanel("map"));
            On("tile-contracts", () => OpenPanel("quests"));
            On("quests-button", () => OpenPanel("quests"));
            On("credits-card", () => OpenPanel("quests")); // les contrats rapportent des crédits
            On("player-card", () => OpenPanel("scores"));
            On("scores-button", () => OpenPanel("scores"));
            On("trophies-button", () => OpenPanel("achievements"));
            On("tile-shop", () => OpenPanel("shop"));
            On("tile-armory", OpenArmory);
            On("tile-training", () => launcher?.Deploy(meta, training: true)); // pas de panneau : lancement direct
            On("deploy-button", TryDeploy);
            // Phase 5 bis (point 5) : le bouton "Fermer" du shop appelle ShopScreenController.Close()
            // sans repasser par ici — l'event garantit que le lobby ré-apparaît sur TOUS les chemins.
            if (shopScreen != null) shopScreen.Closed += OnShopClosed;

            AddDevButton();
            BuildInputMap();
            RenderLobby();
        }

        static Vector2[] Corners(float ax, float ay, float bx, float by, float cx, float cy, float dx, float dy) =>
            new[] { new Vector2(ax, ay), new Vector2(bx, by), new Vector2(cx, cy), new Vector2(dx, dy) };

        static VisualElement ArrowIcon(TacticalIconType type)
        {
            var icon = TacticalIcon.Create(type, Color.white, 46f);
            icon.pickingMode = PickingMode.Ignore;
            return icon;
        }

        static void SetPicture(VisualElement target, Texture texture) =>
            target.style.backgroundImage = texture is RenderTexture photo ? new StyleBackground(Background.FromRenderTexture(photo)) : new StyleBackground(StyleKeyword.None);

        /// L'armurerie est l'onglet Armes de la boutique, sur l'arme équipée.
        void OpenArmory()
        {
            OpenPanel("shop");
            var tab = root.Q<Button>("shop-tab-weapons");
            if (tab == null) return;
            using (var submit = NavigationSubmitEvent.GetPooled()) { submit.target = tab; tab.SendEvent(submit); }
        }

        Rect shownSafeArea;
        Vector2 shownSize;

        /// Encoche et coins arrondis du téléphone : l'accueil se range dans la zone sûre, le décor garde tout l'écran.
        void FitSafeArea()
        {
            var lobby = root?.Q<VisualElement>("lobby");
            var size = root != null ? root.layout.size : Vector2.zero;
            if (lobby == null || !(size.x > 1f) || Screen.width < 1) return;
            var safe = Screen.safeArea;
            if (safe == shownSafeArea && size == shownSize) return;
            shownSafeArea = safe; shownSize = size;
            var insets = SafeInsets(safe, new Vector2(Screen.width, Screen.height), size);
            var area = new Vector2(size.x - insets.x - insets.z, size.y - insets.y - insets.w);
            // Écran très allongé : moins de 1080 unités de haut. Tout l'accueil est réduit d'un bloc plutôt que tassé.
            float k = Mathf.Min(1f, area.y / 1080f);
            var s = lobby.style;
            s.left = insets.x; s.top = insets.y; s.right = StyleKeyword.Auto; s.bottom = StyleKeyword.Auto;
            s.width = area.x / k; s.height = area.y / k;
            s.transformOrigin = new TransformOrigin(0f, 0f);
            s.scale = new Scale(new Vector2(k, k));
        }

        /// Marges gauche, haut, droite, bas en unités d'interface (logique pure).
        public static Vector4 SafeInsets(Rect safe, Vector2 screen, Vector2 panel)
        {
            float x = panel.x / Mathf.Max(1f, screen.x), y = panel.y / Mathf.Max(1f, screen.y);
            return new Vector4(Mathf.Max(0f, safe.xMin) * x, Mathf.Max(0f, screen.y - safe.yMax) * y, Mathf.Max(0f, screen.x - safe.xMax) * x, Mathf.Max(0f, safe.yMin) * y);
        }

        /// Sous les cartes en haut à droite. Absent de la version publiée.
        void AddDevButton()
        {
            var corner = root.Q<VisualElement>("hub-status");
            if (!DevMode.Available || corner == null) return;
            var button = new Button { name = "dev-button" };
            button.AddToClassList("icon-button");
            var s = button.style;
            s.position = Position.Absolute; s.right = 0; s.top = 104; s.width = 310; s.height = 52;
            s.fontSize = 20; s.unityFontStyleAndWeight = FontStyle.Bold;
            void Show()
            {
                button.text = DevMode.Active ? "MODE DÉVELOPPEUR : ACTIVÉ" : "MODE DÉVELOPPEUR";
                s.backgroundColor = DevMode.Active ? new StyleColor(new Color(0.486f, 0.302f, 1f)) : new StyleColor(StyleKeyword.Null);
                s.color = DevMode.Active ? new StyleColor(Color.white) : new StyleColor(StyleKeyword.Null);
            }
            button.clicked += () =>
            {
                if (DevMode.Active) DevMode.Exit(); else DevMode.Enter(db);
                meta.LoadOrCreate();
                Show();
                RenderLobby();
            };
            corner.Add(button);
            Show();
        }

        void BuildInputMap()
        {
            map = new InputActionMap("HomeLobby");

            leftAction = map.AddAction("Left");
            leftAction.AddBinding("<Keyboard>/leftArrow");
            leftAction.AddBinding("<Keyboard>/a");

            rightAction = map.AddAction("Right");
            rightAction.AddBinding("<Keyboard>/rightArrow");
            rightAction.AddBinding("<Keyboard>/d");

            deployAction = map.AddAction("Deploy");
            deployAction.AddBinding("<Keyboard>/enter");
            deployAction.AddBinding("<Keyboard>/numpadEnter");
            deployAction.AddBinding("<Keyboard>/space");

            closeAction = map.AddAction("Close", binding: "<Keyboard>/escape");

            map.Enable();
        }

        void OnDisable() => map?.Disable();
        void OnDestroy() => map?.Disable();

        void Update()
        {
            if (map == null) return;
            FitSafeArea();
            if (leftAction.WasPressedThisFrame()) OnArrowPressed(-1);
            if (rightAction.WasPressedThisFrame()) OnArrowPressed(1);
            if (deployAction.WasPressedThisFrame()) TryDeploy();
            if (closeAction.WasPressedThisFrame()) CloseActivePanel();
        }

        // Bouton "Déployer" + Entrée/Espace : lance la partie normale (pas d'entraînement).
        void TryDeploy() => launcher?.Deploy(meta, training: false);

        /// Affiche le panneau demandé ("shop"|"loadout"|"map"|"settings"|"howto") et masque le
        /// panneau concurrent éventuellement ouvert (un seul overlay actif à la fois, comme le web).
        /// Cas particulier "shop" : délégué à ShopScreenController.Open() (rail d'onglets propre,
        /// pas un simple élément du dict `panels`) plutôt que dupliqué ici.
        public void OpenPanel(string name)
        {
            if (name == "shop")
            {
                if (activePanel != null && activePanel != "shop") CloseActivePanel();
                shopScreen?.Open();
                // Parite shop-guns.png (playtest 2026-07-10) : l'armurerie REMPLACE le lobby (le web
                // masque le hub), elle ne se superpose pas a lui — sinon les cartes Intel/Deployer
                // transparaissent derriere le voile a 40%.
                root?.Q<VisualElement>("lobby")?.AddToClassList("hidden");
                activePanel = "shop";
                return;
            }

            if (!panels.TryGetValue(name, out var panel) || panel == null) return;
            RenderPanel(name);
            if (activePanel != null && activePanel != name)
            {
                if (activePanel == "shop") CloseShop();
                else if (panels.TryGetValue(activePanel, out var previous)) previous.AddToClassList("hidden");
            }
            panel.RemoveFromClassList("hidden");
            activePanel = name;
        }

        /// Contenu à jour juste avant l'ouverture ; ce qui est ouvert est considéré comme vu (pastilles).
        void RenderPanel(string name)
        {
            var save = meta.Data;
            switch (name)
            {
                case "settings": settingsPanel?.Render(save); break;
                case "loadout": loadoutPanel?.Render(save); break;
                case "map": mapPanel?.Render(save); break;
                case "quests": boards.RenderQuests(save); HomeSeen.Set("contracts", HomeBoards.Seed); break;
                case "achievements": boards.RenderAchievements(save); HomeSeen.Set("achievements", save.unlockedAchievements.Count); break;
                case "scores": boards.RenderScores(save); break;
            }
        }

        /// Échap : ferme le panneau ouvert ; si aucun n'est ouvert, ne fait rien (comme au lobby web).
        public void CloseActivePanel()
        {
            if (activePanel == null) return;
            if (activePanel == "shop") CloseShop();
            else if (panels.TryGetValue(activePanel, out var panel)) panel.AddToClassList("hidden");
            activePanel = null;
            RenderLobby(); // carte, bonus ou difficulté ont pu changer
        }

        void CloseShop()
        {
            shopScreen?.Close(); // la restauration du lobby passe par l'event Closed (OnShopClosed)
        }

        void OnShopClosed()
        {
            root?.Q<VisualElement>("lobby")?.RemoveFromClassList("hidden");
            if (activePanel == "shop") activePanel = null;
            RenderLobby(); // arme, masque, costume et crédits ont pu changer dans la boutique
        }

        LobbyBackdrop backdrop;

        /// Le décor et la carte MAPS suivent la carte choisie ; sur un fond sombre, les textes posés dessus passent en clair.
        public void RefreshBackdrop()
        {
            if (meta == null || meta.Data == null || root == null) return;
            string chosen = meta.Data.settings.mapId;
            foreach (var id in new[] { "utopia", "orion", "urban" }) mapCard?.EnableInClassList("map-card-" + id, id == chosen);
            if (mapName != null) mapName.text = chosen == "orion" ? "ORION" : chosen == "urban" ? "ARÈNE URBAINE" : "UTOPIA";
            if (backdrop == null) backdrop = FindAnyObjectByType<LobbyBackdrop>();
            if (backdrop == null) return;
            backdrop.Show(chosen);
            root.Q<VisualElement>("home-root")?.EnableInClassList("dark-backdrop", backdrop.Dark);
        }

        /// Re-render idempotent de tout le lobby depuis SaveData/GameDatabase. Seul le tirage des contrats du jour est
        /// complété en mémoire, avec la même graine qu'en partie : rien n'est enregistré ici.
        public void RenderLobby()
        {
            var save = meta != null ? meta.Data : null;
            if (save == null || db == null) return;

            int rank = RankRules.OperatorRank(save.bestWave); // web: updateHomeMeta (main.js:56-57)
            float fill = RankRules.OperatorRankFill(save.bestWave);
            rankLabel.text = $"RANG {rank}";
            rankBarFill.style.width = new Length(fill * 100f, LengthUnit.Percent);
            creditsChip.text = save.money.ToString();
            save.equipped.TryGetValue("helmet", out var helmet);
            save.equipped.TryGetValue("costume", out var costume);
            var weapon = Array.Find(db.weapons, w => w != null && w.id == save.selectedWeapon);

            RenderCards(save, weapon);
            RefreshBackdrop();
            stage?.SetPaints(save);
            stage?.SetEquippedHelmet(helmet);
            stage?.SetEquippedCostume(costume);
            stage?.SetWeapon(weapon);
            RenderCharacterSelector(save);
        }

        void RenderCards(Game.Data.Save.SaveData save, WeaponData weapon)
        {
            SetPicture(armoryPicture, studio.Weapon("armory", weapon, save));

            var offer = Featured(save);
            SetPicture(shopPicture, studio.Weapon("shop", offer ?? weapon, save));
            shopOffer.text = offer != null ? $"{offer.displayName.ToUpperInvariant()} · {HomeBoards.Number(offer.price)} CR" : "";

            streakPictures.Clear();
            foreach (var key in save.selectedLoadout)
            {
                var sprite = StreakGauge.Icon(key);
                if (sprite == null) continue;
                var image = new Image { sprite = sprite, name = "streak-" + key, pickingMode = PickingMode.Ignore };
                image.AddToClassList("streak-picture");
                streakPictures.Add(image);
            }

            HomeBoards.EnsureToday(save, db);
            var (done, total, toWin) = HomeBoards.Contracts(save, db);
            contractsSub.text = total == 0 ? "" : done == total ? "TOUS REMPLIS !" : $"{done}/{total} · {HomeBoards.Number(toWin)} CR À GAGNER";
            SetPicture(contractsPicture, studio.Model("contracts", "crate", db.placeholders != null ? db.placeholders.carePackageModel : null));

            int newContracts = HomeSeen.Get("contracts") == HomeBoards.Seed ? 0 : total - done;
            Badge("contracts-badge", newContracts);
            Badge("quests-badge", newContracts);
            Badge("packs-badge", PackCatalog.Config != null ? PackRules.FreeCount(save, PackCatalog.Config, PackCatalog.Today) : 0);
            Badge("trophies-badge", save.unlockedAchievements.Count - (int)HomeSeen.Get("achievements"));

            difficultyValue.text = save.settings.difficulty switch { "facile" => "FACILE", "difficile" => "DIFFICILE", _ => "NORMAL" };
        }

        void Badge(string badge, int count)
        {
            var label = root.Q<Label>(badge);
            label.text = count > 9 ? "9+" : count.ToString();
            label.EnableInClassList("hidden", count <= 0);
        }

        /// Arme mise en avant sur la carte Boutique : la plus belle que le joueur peut s'offrir, sinon la moins chère. Null s'il a tout.
        WeaponData Featured(Game.Data.Save.SaveData save)
        {
            WeaponData best = null;
            foreach (var w in db.weapons)
            {
                if (w == null || w.modelPrefab == null || save.ownedWeapons.Contains(w.id)) continue;
                bool affordable = w.price <= save.money;
                if (best == null) { best = w; continue; }
                bool bestAffordable = best.price <= save.money;
                if (affordable != bestAffordable ? affordable : affordable ? w.price > best.price : w.price < best.price) best = w;
            }
            return best;
        }

        void RenderCharacterSelector(Game.Data.Save.SaveData save)
        {
            // web: rebuildLobbyCharacters — filtre le catalogue par possession, ordre du catalogue conservé.
            ownedCharacters = Array.FindAll(db.characters, c => c != null && save.ownedCharacters.Contains(c.id));

            if (ownedCharacters.Length == 0)
            {
                charName.text = "—";
                return;
            }

            int index = Array.FindIndex(ownedCharacters, c => c.id == save.selectedCharacterId);
            if (index < 0) index = 0;

            charName.text = ownedCharacters[index].displayName.ToUpperInvariant();
            stage?.ShowCharacter(ownedCharacters[index].id);

            studio.Portrait(ownedCharacters[index], save);
            var arrows = ownedCharacters.Length > 1 ? DisplayStyle.Flex : DisplayStyle.None;
            charPrev.style.display = arrows;
            charNext.style.display = arrows;
        }

        // web : les flèches ne pilotent le sélecteur de perso qu'au lobby et sur l'onglet
        // Personnage de la boutique — jamais depuis les autres panneaux/onglets (point 1
        // feedback n°3 : un appui ← → depuis Armes/Boost/Réglages changeait le perso).
        void OnArrowPressed(int direction)
        {
            if (activePanel == null) { ChangeCharacter(direction); return; }
            if (activePanel == "shop" && shopScreen != null && shopScreen.IsCharacterTabActive)
            {
                if (direction < 0) shopScreen.CharacterPrev(); else shopScreen.CharacterNext();
            }
            // Tout autre panneau/onglet : les flèches sont inertes.
        }

        void ChangeCharacter(int direction)
        {
            if (ownedCharacters.Length == 0) return;
            var save = meta.Data;
            int current = Array.FindIndex(ownedCharacters, c => c.id == save.selectedCharacterId);
            if (current < 0) current = 0;
            int next = ((current + direction) % ownedCharacters.Length + ownedCharacters.Length) % ownedCharacters.Length;

            if (!ShopRules.SelectCharacter(save, ownedCharacters[next].id)) return;
            meta.Persist();
            RenderLobby();
        }
    }
}
