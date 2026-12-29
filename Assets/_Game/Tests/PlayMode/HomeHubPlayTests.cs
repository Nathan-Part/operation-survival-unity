#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using Game.Data;
using Game.Data.Save;
using Game.Runtime.UI.Tactical;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Runtime.PlayTests
{
    /// Accueil : chaque bouton ouvre le bon écran, l'arme, le portrait et les cartes montrent les vrais choix du joueur.
    public class HomeHubPlayTests
    {
        VisualElement root;
        HomeController home;
        LobbyCharacterStage stage;
        MetaProgress meta;

        static readonly string[] Panels = { "shop-panel", "loadout-panel", "map-panel", "settings-panel", "howto-panel", "quests-panel", "achievements-panel", "scores-panel" };

        IEnumerator Load(System.Action<SaveData> prepare = null)
        {
            Assert.IsNotNull(MetaProgress.PathOverride, "jamais la vraie sauvegarde");
            HomeSeen.Forget();
            var save = new SaveData { money = 1240 };
            prepare?.Invoke(save);
            File.WriteAllText(MetaProgress.PathOverride, SaveMigration.ToJson(save));
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Home.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null; yield return null;
            root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            home = Object.FindAnyObjectByType<HomeController>();
            stage = Object.FindAnyObjectByType<LobbyCharacterStage>();
            meta = Object.FindAnyObjectByType<MetaProgress>();
        }

        void Press(string name)
        {
            var button = root.Q<Button>(name);
            Assert.IsNotNull(button, name + " absent");
            using (var submit = NavigationSubmitEvent.GetPooled()) { submit.target = button; button.SendEvent(submit); }
        }

        bool Hidden(string element) => root.Q(element).ClassListContains("hidden");

        /// Moyenne et contraste des pixels visibles d'une photo : une photo vide ou unie est un échec.
        static Color[] Pixels(VisualElement element)
        {
            var photo = element.resolvedStyle.backgroundImage.renderTexture;
            Assert.IsNotNull(photo, element.name + " : pas de photo");
            var before = RenderTexture.active;
            RenderTexture.active = photo;
            var copy = new Texture2D(photo.width, photo.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, photo.width, photo.height), 0, 0);
            RenderTexture.active = before;
            var pixels = copy.GetPixels();
            Object.Destroy(copy);
            return pixels;
        }

        static float Difference(Color[] a, Color[] b) => a.Zip(b, (x, y) => Mathf.Abs(x.r * x.a - y.r * y.a) + Mathf.Abs(x.g * x.a - y.g * y.a) + Mathf.Abs(x.b * x.a - y.b * y.a)).Average();

        static void AssertPhotographed(Color[] pixels, string what)
        {
            float filled = pixels.Count(p => p.a > 0.5f) / (float)pixels.Length;
            Assert.That(filled, Is.InRange(0.05f, 0.95f), what + " : sujet absent, ou fond opaque");
            Assert.Greater(pixels.Where(p => p.a > 0.5f).Max(p => p.maxColorComponent), 0.15f, what + " : photo noire");
        }

        [UnityTest]
        public IEnumerator EveryButton_OpensItsScreen_AndBackReturnsToTheLobby()
        {
            yield return Load();
            foreach (var (button, panel) in new[]
            {
                ("tile-armory", "shop-panel"), ("tile-shop", "shop-panel"), ("tile-loadout", "loadout-panel"), ("tile-map", "map-panel"),
                ("tile-contracts", "quests-panel"), ("quests-button", "quests-panel"), ("credits-card", "quests-panel"),
                ("trophies-button", "achievements-panel"), ("scores-button", "scores-panel"), ("player-card", "scores-panel"),
                ("settings-button", "settings-panel"), ("difficulty-button", "settings-panel"), ("howto-button", "howto-panel"),
            })
            {
                Press(button);
                yield return null;
                foreach (var p in Panels) Assert.AreEqual(p != panel, Hidden(p), $"{button} : {p}");
                Assert.Greater(root.Q(panel).childCount, 0, $"{button} ouvre un écran vide");
                home.CloseActivePanel();
                yield return null;
                foreach (var p in Panels) Assert.IsTrue(Hidden(p), $"{p} resté ouvert après {button}");
                Assert.IsFalse(Hidden("lobby"));
            }
        }

        [UnityTest]
        public IEnumerator Armory_OpensTheWeaponsTab()
        {
            yield return Load();
            home.OpenPanel("shop"); yield return null;
            Press("shop-tab-player"); yield return null;
            home.CloseActivePanel(); yield return null;
            Press("tile-armory"); yield return null; yield return null;
            Assert.IsFalse(Hidden("shop-tab-content-weapons"), "l'onglet Armes n'est pas ouvert");
        }

        [UnityTest]
        public IEnumerator NoButtonIsDead()
        {
            yield return Load();
            string[] known = { "player-card", "credits-card", "settings-button", "tile-armory", "tile-loadout", "tile-training", "tile-map", "tile-shop",
                "tile-contracts", "quests-button", "difficulty-button", "howto-button", "scores-button", "trophies-button", "char-prev", "char-next", "deploy-button", "dev-button" };
            foreach (var b in root.Q("lobby").Query<Button>().ToList()) CollectionAssert.Contains(known, b.name, "bouton sans fonction vérifiée");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Training_StartsAGame()
        {
            yield return Load();
            Press("tile-training");
            float limit = Time.realtimeSinceStartup + 60f;
            while (Object.FindAnyObjectByType<PlayerMotor>() == null && Time.realtimeSinceStartup < limit) yield return null;
            Assert.IsNotNull(Object.FindAnyObjectByType<PlayerMotor>(), "l'entraînement ne démarre pas");
        }

        [UnityTest]
        public IEnumerator Weapon_InHandsAndOnTheCard_FollowsTheSelection()
        {
            yield return Load(s => { s.ownedWeapons.Add("aeterna"); s.ownedWeapons.Add("raptor"); s.selectedWeapon = "aeterna"; });
            Assert.AreEqual("aeterna", stage.HeldWeapon?.id);
            Assert.IsTrue(stage.HeldWeaponModel.activeInHierarchy, "arme invisible dans les mains");
            var first = Pixels(root.Q("armory-picture"));
            AssertPhotographed(first, "Aeterna");

            home.OpenPanel("shop"); yield return null; yield return null;
            Assert.IsNull(stage.HeldWeapon, "arme rangée pendant la boutique");
            meta.Data.selectedWeapon = "raptor";
            home.CloseActivePanel(); yield return null; yield return null;

            Assert.AreEqual("raptor", stage.HeldWeapon?.id);
            Assert.IsTrue(stage.HeldWeaponModel.activeInHierarchy);
            Assert.AreEqual(1, stage.GetComponentsInChildren<Transform>().Count(t => t.name == "HeldWeapon"), "une seule arme en main");
            var second = Pixels(root.Q("armory-picture"));
            AssertPhotographed(second, "Raptor X5");
            Assert.Greater(Difference(first, second), 0.01f, "la carte montre encore l'ancienne arme");
        }

        [UnityTest]
        public IEnumerator WeaponColour_ShowsOnTheCardAndInHands()
        {
            yield return Load(s => { s.ownedWeapons.Add("raptor"); s.selectedWeapon = "raptor"; });
            var plain = Pixels(root.Q("armory-picture"));
            const string paint = "red";
            meta.Data.ownedPaints["raptor"] = new System.Collections.Generic.List<string> { paint };
            meta.Data.selectedPaints["raptor"] = paint;
            home.RenderLobby(); yield return null;
            Assert.Greater(Difference(plain, Pixels(root.Q("armory-picture"))), 0.005f, "couleur absente de la carte");
            Assert.IsNotNull(stage.HeldWeaponModel.GetComponent<PaintedModel>(), "couleur absente de l'arme en main");
        }

        [UnityTest]
        public IEnumerator Portrait_FollowsCharacterAndMask()
        {
            yield return Load(s => { s.ownedCharacters.Add("perso:robot"); s.selectedCharacterId = "perso:blue-soldier"; });
            for (int i = 0; i < 12; i++) yield return null;
            var blue = Pixels(root.Q("player-portrait"));
            AssertPhotographed(blue, "portrait");
            string name = root.Q<Label>("char-name").text;
            Press("char-next");
            for (int i = 0; i < 12; i++) yield return null;
            Assert.AreNotEqual(name, root.Q<Label>("char-name").text);
            Assert.Greater(Difference(blue, Pixels(root.Q("player-portrait"))), 0.01f, "portrait de l'ancien personnage");
            Assert.AreEqual(1, stage.GetComponentsInChildren<Animator>().Length);
        }

        [UnityTest]
        public IEnumerator MapCard_FollowsTheChosenMap()
        {
            yield return Load();
            var card = root.Q<HubCard>("tile-map");
            foreach (var id in new[] { "orion", "urban", "utopia" })
            {
                Press("tile-map"); yield return null;
                Press("map-item-" + id); yield return null;
                home.CloseActivePanel(); yield return null; yield return null;
                Assert.AreEqual("map-" + id, card.Picture != null ? card.Picture.name : null);
            }
        }

        [UnityTest]
        public IEnumerator Contracts_AreTodays_AndTheBadgeGoesAwayOnceSeen()
        {
            yield return Load();
            Assert.AreEqual(3, meta.Data.daily.contracts.Count);
            StringAssert.Contains("0/3", root.Q<Label>("contracts-sub").text);
            Assert.IsFalse(Hidden("quests-badge"), "nouveaux contrats : pastille attendue");
            Assert.IsTrue(Hidden("trophies-badge"), "aucun succès : pas de pastille");
            Press("quests-button"); yield return null;
            Assert.AreEqual(3, root.Q("quests-panel").Query(className: "quest-row").ToList().Count);
            home.CloseActivePanel(); yield return null;
            Assert.IsTrue(Hidden("quests-badge"));
            Assert.IsTrue(Hidden("contracts-badge"));
        }

        [UnityTest]
        public IEnumerator ScoresAndTrophies_ShowTheRealNumbers()
        {
            yield return Load(s =>
            {
                s.bestWave = 12; s.bestCombo = 34;
                s.leaderboard.Add(new LeaderboardEntry { score = 15300, wave = 12, kills = 88, headshots = 20, accuracy = 0.42f, date = "2026-12-01" });
                s.unlockedAchievements.Add(Resources.FindObjectsOfTypeAll<GameDatabase>().First().achievements.First(a => a != null).id);
            });
            Assert.IsFalse(Hidden("trophies-badge"), "succès jamais vu : pastille attendue");
            Press("scores-button"); yield return null;
            var texts = root.Q("scores-panel").Query<Label>().ToList().Select(l => l.text).ToList();
            foreach (var expected in new[] { HomeBoards.Number(15300), "34", "42 %", "88", "01/12/26" }) CollectionAssert.Contains(texts, expected);
            home.CloseActivePanel(); yield return null;
            Press("trophies-button"); yield return null;
            Assert.AreEqual(1, root.Q("achievements-panel").Query(className: "board-done").ToList().Count);
            home.CloseActivePanel(); yield return null;
            Assert.IsTrue(Hidden("trophies-badge"));
        }

        [UnityTest]
        public IEnumerator Layout_FitsPhones_AndLeavesTheHeroClear([Values(1920, 2400)] int width)
        {
            yield return Load(s => s.ownedCharacters.Add("perso:robot"));
            var document = Object.FindAnyObjectByType<UIDocument>();
            var original = document.panelSettings;
            var target = new RenderTexture(width, 1080, 24);
            var settings = Object.Instantiate(original);
            settings.targetTexture = target;
            document.panelSettings = settings;
            Camera.main.aspect = width / 1080f;
            for (int i = 0; i < 6; i++) yield return null;
            root = document.rootVisualElement;
            var buttons = root.Q("lobby").Query<Button>().ToList().Where(b => b.name != "dev-button").ToList();
            foreach (var b in buttons)
            {
                var r = b.worldBound;
                Assert.That(r.xMin >= 0 && r.yMin >= 0 && r.xMax <= root.worldBound.width + 1f && r.yMax <= root.worldBound.height + 1f, $"{b.name} sort de l'écran : {r}");
                Assert.GreaterOrEqual(Mathf.Min(r.width, r.height) / root.worldBound.height, 0.075f, b.name + " trop petit au doigt");
                foreach (var other in buttons)
                    if (other != b) Assert.IsFalse(other.worldBound.Overlaps(r), $"{b.name} recouvre {other.name}");
            }
            // Le héros, de la tête aux pieds, entre les cartes.
            Vector3 foot = Camera.main.WorldToViewportPoint(stage.transform.position), head = Camera.main.WorldToViewportPoint(stage.transform.position + Vector3.up * 1.8f);
            float w = root.worldBound.width, h = root.worldBound.height, half = 0.35f * (head.y - foot.y) * h / 1.8f;
            var hero = Rect.MinMaxRect(foot.x * w - half, (1f - head.y) * h, foot.x * w + half, (1f - foot.y) * h);
            foreach (var b in buttons) Assert.IsFalse(b.worldBound.Overlaps(hero), $"{b.name} {b.worldBound} recouvre le héros {hero}");
            document.panelSettings = original;
            Object.Destroy(settings); target.Release();
        }
    }
}
#endif
