#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Data;
using Game.Data.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.UIElements;
using UIButton = UnityEngine.UI.Button;

namespace Game.Runtime.PlayTests
{
    /// Mode développeur : accès à tout, chaque bouton du panneau, sauvegarde intacte à l'octet près, et rien de changé quand il est éteint.
    public class DevModePlayTests
    {
        Keyboard keyboard;
        InputSettings.BackgroundBehavior background;
        InputSettings.EditorInputBehaviorInPlayMode editor;
        string previousPath, file;
        byte[] before;

        PlayerHealth health; WaveManager waves; MetaProgress meta; WeaponController weapon; ConsumableThrower thrower; PowerUpRuntime powerups;
        DevPanel panel;
        static GameDatabase Db => UnityEditor.AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");

        [SetUp]
        public void Prepare()
        {
            Time.timeScale = 1f;
            var s = InputSystem.settings;
            background = s.backgroundBehavior; editor = s.editorInputBehaviorInPlayMode;
            s.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            s.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();

            // Une partie déjà entamée, dans un fichier à part : jamais celle du joueur.
            Assert.IsNotNull(MetaProgress.PathOverride, "sauvegarde du joueur protégée");
            previousPath = MetaProgress.PathOverride;
            file = Path.Combine(Application.temporaryCachePath, "devmode-copie.json");
            var save = new SaveData { money = 321, bestWave = 7, bestScore = 1234, xp = 555, selectedLoadout = new List<string> { "turret", "mine", "dog" } };
            save.consumables["frag"] = 2;
            save.settings.volume = 0.15f;
            save.settings.defaultView = "first";
            File.WriteAllText(file, SaveMigration.ToJson(save));
            before = File.ReadAllBytes(file);
            MetaProgress.PathOverride = file;
        }

        [TearDown]
        public void Clean()
        {
            DevMode.Exit();
            Time.timeScale = 1f;
            foreach (var m in Object.FindObjectsByType<MetaProgress>(FindObjectsInactive.Include)) Object.DestroyImmediate(m); // plus rien n'écrit ensuite
            MetaProgress.PathOverride = previousPath;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editor;
        }

        static IEnumerator Load(string scene)
        {
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode($"Assets/_Game/Scenes/{scene}.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null; yield return null;
        }

        /// Partie en mode développeur, vagues arrêtées, joueur intouchable.
        IEnumerator Play(string scene)
        {
            DevMode.Enter(Db);
            yield return Load(scene);
            Find();
            Assert.IsNotNull(panel, "panneau absent");
            waves.StopWaves();
            health.incomingMult = 0f;
        }

        void Find()
        {
            health = Object.FindAnyObjectByType<PlayerHealth>(); waves = Object.FindAnyObjectByType<WaveManager>();
            meta = Object.FindAnyObjectByType<MetaProgress>(); weapon = Object.FindAnyObjectByType<WeaponController>();
            thrower = Object.FindAnyObjectByType<ConsumableThrower>(); powerups = Object.FindAnyObjectByType<PowerUpRuntime>();
            panel = Object.FindAnyObjectByType<DevPanel>();
        }

        IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key)); yield return null; yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null; yield return null;
        }

        UIButton Button(string id) => panel.GetComponentsInChildren<UIButton>(true).FirstOrDefault(b => b.name == "Dev:" + id);
        string Status => panel.GetComponentsInChildren<Text>(true).First(t => t.name == "Status").text;

        void Click(int tab, string id)
        {
            panel.Open();
            Assert.IsTrue(panel.IsOpen, "panneau refusé");
            panel.Show(tab);
            var button = Button(id);
            Assert.IsNotNull(button, $"bouton {id} absent de l'onglet {DevPanel.Tabs[tab]}");
            button.onClick.Invoke();
        }

        void AssertFileUntouched(string when) => CollectionAssert.AreEqual(before, File.ReadAllBytes(file), "sauvegarde modifiée : " + when);

        static void Submit(UnityEngine.UIElements.Button button)
        { using (var submit = NavigationSubmitEvent.GetPooled()) { submit.target = button; button.SendEvent(submit); } }

        // ------------------------------------------------------------------ éteint

        [UnityTest, Timeout(120000)]
        public IEnumerator Off_TheGameIsUnchanged()
        {
            Assert.IsFalse(DevMode.Active, "éteint par défaut");
            yield return Load("Slice");
            Find();
            Assert.IsNull(panel);
            Assert.IsNull(GameObject.Find("DevTag"));
            Assert.AreEqual(321, meta.Data.money);
            Assert.AreEqual(2, meta.Data.consumables["frag"]);
            Assert.IsNull(health.GetComponent<ExosuitPilot>(), "robot non choisi : absent, comme avant");
            Assert.IsFalse(health.invincible || thrower.Unlimited || weapon.infiniteAmmo);
            yield return Press(Key.F1);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(DevMode.PanelOpen);
            thrower.Throw("frag");
            Assert.AreEqual(1, SaveMigration.FromJson(File.ReadAllText(file)).consumables["frag"], "le vrai jeu dépense et sauvegarde toujours");
        }

        // ------------------------------------------------------------------ accueil et sauvegarde

        [UnityTest, Timeout(120000)]
        public IEnumerator HomeButton_UnlocksEverything_ThenGivesTheRealSaveBack()
        {
            yield return Load("Home");
            var root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            meta = Object.FindAnyObjectByType<MetaProgress>();
            var button = root.Q<UnityEngine.UIElements.Button>("dev-button");
            Assert.IsNotNull(button, "bouton absent de l'accueil");
            StringAssert.DoesNotContain("ACTIVÉ", button.text);

            Submit(button);
            yield return null;
            Assert.IsTrue(DevMode.Active);
            StringAssert.Contains("ACTIVÉ", button.text);
            var db = Db; var save = meta.Data;
            foreach (var w in db.weapons.Where(x => x != null)) Assert.Contains(w.id, save.ownedWeapons);
            foreach (var c in db.characters.Where(x => x != null)) Assert.Contains(c.id, save.ownedCharacters);
            foreach (var a in db.accessories.Where(x => x != null)) Assert.Contains(a.id, save.ownedAccessories);
            foreach (var d in db.dances.Where(x => x != null)) Assert.Contains(d.id, save.ownedDances);
            foreach (var b in db.boosts.Where(x => x != null)) Assert.Contains(b.id, save.ownedBoosts);
            foreach (var c in db.consumables.Where(x => x != null)) Assert.GreaterOrEqual(save.consumables[c.key], DevMode.Stock);
            Assert.AreEqual(DevMode.Credits.ToString(), root.Q<Label>("credits-chip").text);

            save.selectedWeapon = db.weapons.Last(w => w != null).id; save.settings.volume = 0.9f; save.money -= 500;
            meta.Persist();
            meta.SendMessage("OnApplicationPause", true);
            AssertFileUntouched("achats et réglages à l'accueil");

            Submit(button);
            yield return null;
            Assert.IsFalse(DevMode.Active);
            Assert.AreEqual(321, meta.Data.money);
            Assert.AreEqual("default", meta.Data.selectedWeapon);
            Assert.AreEqual(0.15f, meta.Data.settings.volume);
            Assert.AreEqual("321", root.Q<Label>("credits-chip").text);
            AssertFileUntouched("sortie du mode");
            meta.Persist();
            Assert.AreEqual(321, SaveMigration.FromJson(File.ReadAllText(file)).money, "la vraie progression s'enregistre à nouveau");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator AWholeGame_NeverTouchesTheFile()
        {
            var stamp = File.GetLastWriteTimeUtc(file);
            yield return Play("Slice");
            waves.JumpTo(3);
            waves.StopWaves();
            Click(5, "ennemi:" + Db.enemies.First(e => e != null).id + ":5");
            Click(5, "ennemis:tuer");
            Click(6, "joueur:credits");
            panel.Close();
            thrower.Throw("frag"); thrower.UseMedkit();
            meta.Data.selectedCharacterId = "autre"; meta.Persist();
            health.incomingMult = 1f; health.shield = null; health.DisableSecondWind();
            health.TakeDamage(1e6f); // mort : records, classement et succès s'enregistrent
            Assert.AreEqual(0f, health.Health);
            yield return null;
            meta.SendMessage("OnApplicationPause", true);
            meta.SendMessage("OnApplicationQuit");
            AssertFileUntouched("partie complète, mort, mise en veille et fermeture");
            Assert.AreEqual(stamp, File.GetLastWriteTimeUtc(file), "fichier réécrit");

            var session = meta.Data;
            yield return Load("Home");
            meta = Object.FindAnyObjectByType<MetaProgress>();
            Assert.AreSame(session, meta.Data, "la partie de travail suit de scène en scène");
            DevMode.Exit(); meta.LoadOrCreate();
            Assert.AreEqual(321, meta.Data.money);
            Assert.AreEqual(7, meta.Data.bestWave);
            Assert.AreEqual(0, meta.Data.leaderboard.Count);
            AssertFileUntouched("retour à la vraie partie");
        }

        // ------------------------------------------------------------------ panneau

        [UnityTest, Timeout(120000)]
        public IEnumerator Panel_PausesTheGame_AndClosesCleanly()
        {
            yield return Play("Slice");
            Assert.IsNotNull(GameObject.Find("DevTag"), "étiquette MODE DEV absente");
            var pause = Object.FindAnyObjectByType<HudPauseMenu>();

            yield return Press(Key.F1);
            Assert.IsTrue(panel.IsOpen); Assert.AreEqual(0f, Time.timeScale);
            for (int i = 0; i < DevPanel.Tabs.Length; i++) { panel.Show(i); Assert.Greater(panel.GetComponentsInChildren<UIButton>().Count(b => b.name.StartsWith("Dev:")), 2, DevPanel.Tabs[i]); }
            int frags = thrower.Stock("frag");
            yield return Press(Key.B);
            Assert.AreEqual(frags, thrower.Stock("frag"), "aucune touche du jeu ne passe");
            yield return Press(Key.Escape);
            Assert.IsFalse(panel.IsOpen); Assert.IsFalse(pause.IsOpen, "Échap ferme le panneau, sans ouvrir la pause");
            Assert.AreEqual(1f, Time.timeScale);

            yield return Press(Key.Escape);
            Assert.IsTrue(pause.IsOpen);
            yield return Press(Key.F1);
            Assert.IsFalse(panel.IsOpen, "pas de panneau par-dessus la pause");
            yield return Press(Key.Escape);
            Assert.AreEqual(1f, Time.timeScale);

            // Vitesse choisie : gardée après le panneau et après une pause.
            Click(6, "vitesse:0.25"); panel.Close();
            Assert.AreEqual(0.25f, Time.timeScale);
            pause.Toggle(); yield return null; Assert.AreEqual(0f, Time.timeScale);
            pause.Toggle(); yield return null; yield return null; Assert.AreEqual(0.25f, Time.timeScale);
            Click(6, "vitesse:2"); panel.Close(); Assert.AreEqual(2f, Time.timeScale);
            yield return Load("Home");
            Assert.AreEqual(1f, Time.timeScale, "vitesse normale en quittant la partie");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Streak_EveryRewardLaunches_AgainAndAgain()
        {
            yield return Play("Utopia");
            var loadout = health.GetComponent<LoadoutController>();
            var keys = loadout.Keys.ToArray();
            CollectionAssert.IsSubsetOf(new[] { "turret", "mine", "airstrike", "carepackage", "dog", "raptor", "exosuit" }, keys);
            for (int round = 0; round < 2; round++)
            {
                foreach (string key in new[] { "turret", "mine", "airstrike", "carepackage", "dog" })
                {
                    Click(0, "serie:" + key);
                    Assert.IsFalse(panel.IsOpen, key + " : " + Status);
                    yield return new WaitForSeconds(0.1f);
                }
                Assert.AreEqual(round + 1, Object.FindObjectsByType<Turret>(FindObjectsInactive.Exclude).Length, "tourelles");
                Assert.IsNotNull(PetController.Current, "chien");
            }
            for (int round = 0; round < 2; round++) // deux fois dans la même vague
            {
                Click(0, "serie:raptor");
                var ride = health.GetComponent<RaptorRide>();
                Assert.IsTrue(ride.IsRiding, "raptor : " + Status);
                Click(0, "serie:turret");
                Assert.IsTrue(panel.IsOpen, "à bord, même règle que le vrai jeu"); StringAssert.Contains("Descends", Status);
                panel.Close();
                float limit = Time.realtimeSinceStartup + 20f;
                while (ride.IsRiding && Time.realtimeSinceStartup < limit) { yield return new WaitForSeconds(0.5f); yield return Press(Key.Tab); }
                Assert.IsFalse(ride.IsRiding, "descente du raptor");
            }
            Click(0, "serie:exosuit");
            var pilot = health.GetComponent<ExosuitPilot>();
            Assert.IsNotNull(pilot.Suit, "robot : " + Status);
            Click(0, "serie:exosuit");
            Assert.IsTrue(panel.IsOpen); Assert.IsNotEmpty(Status, "refus expliqué");
            panel.Close();
            yield return new WaitForSeconds(2.4f);
            pilot.Board();
            Assert.IsTrue(pilot.IsPiloting, "on pilote le robot");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Bonus_EveryOneActivates()
        {
            yield return Play("Slice");
            foreach (var data in Db.powerUps.Where(p => p != null && p.id != BeastForm.Id))
            {
                Click(1, "bonus:" + data.id);
                if (!data.isInstant) Assert.IsTrue(powerups.IsActive(data.id), data.id);
            }
            Click(1, "bonus:" + BeastForm.Id);
            Assert.IsTrue(powerups.Transformed, "forme bestiale");
            panel.Close();
            yield return null; yield return null;
            Assert.IsTrue(health.GetComponent<BeastForm>().Active);
            Click(3, "arme:" + Db.weapons.First(w => w != null).id);
            StringAssert.Contains("bestiale", Status);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Items_FillAndUnlimited()
        {
            yield return Play("Slice");
            foreach (var c in Db.consumables.Where(x => x != null))
            {
                meta.Data.consumables[c.key] = 0;
                Click(2, "objet:" + c.key);
                Assert.GreaterOrEqual(thrower.Stock(c.key), DevMode.Stock, c.key);
            }
            panel.Close();
            thrower.Throw("frag");
            Assert.AreEqual(DevMode.Stock - 1, thrower.Stock("frag"), "sans « illimité », le stock baisse");
            Click(2, "objets:remplir"); Assert.AreEqual(DevMode.Stock, thrower.Stock("frag"));
            Click(2, "objets:illimites"); panel.Close();
            for (int i = 0; i < 5; i++) thrower.Throw("frag");
            Assert.AreEqual(DevMode.Stock, thrower.Stock("frag"));
            Click(2, "objets:munitions"); Assert.IsTrue(weapon.infiniteAmmo);
            Click(2, "objets:munitions"); Assert.IsFalse(weapon.infiniteAmmo);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Weapons_EveryOneIsInHand_InBothViews()
        {
            yield return Play("Slice");
            var view = health.GetComponent<PlayerViewController>();
            var avatar = health.GetComponent<PlayerAvatar>();
            view.SetMode(ViewMode.First);
            foreach (var data in Db.weapons.Where(w => w != null))
            {
                Click(3, "arme:" + data.id);
                panel.Close();
                yield return null; yield return null;
                Assert.AreSame(data, weapon.Weapon, data.id);
                Assert.AreEqual(1, Object.FindObjectsByType<ViewmodelController>(FindObjectsInactive.Include).Length, data.id + " : une seule arme en vue 1re personne");
                Assert.IsTrue(view.viewmodel.gameObject.activeInHierarchy, data.id);
                if (data.modelPrefab != null) Assert.IsTrue(view.viewmodel.GetComponentsInChildren<Renderer>().Any(r => r.enabled), data.id + " invisible");
                Assert.AreEqual(data.id == "lmg", weapon.isLmg);
                Assert.IsNotNull(avatar.Holder, data.id);
            }
        }

        // ------------------------------------------------------------------ véhicules

        static Vehicle Find(VehicleKind kind) => Object.FindObjectsByType<Vehicle>(FindObjectsInactive.Exclude).FirstOrDefault(v => v.kind == kind);

        [UnityTest, Timeout(240000)]
        public IEnumerator Vehicles_BringRepairExplode()
        {
            yield return Play("Orion");
            foreach (var kind in new[] { VehicleKind.Car, VehicleKind.Helicopter })
            {
                var v = Find(kind);
                Click(4, "amener:" + kind);
                yield return null; yield return null;
                string said = Status;
                panel.Close();
                Assert.Less(Vector3.Distance(v.transform.position, health.transform.position), 40f, $"{kind} : {said}");
                yield return new WaitForSeconds(0.5f);
                var spot = v.transform.position;
                health.GetComponent<VehicleDriver>().Enter(v);
                Assert.AreSame(v, Vehicle.Occupied, "on y monte");
                yield return new WaitForSeconds(0.3f);
                Assert.Less(Vector3.Distance(spot, v.transform.position), 1f, "il ne saute pas en démarrant");
                Assert.IsTrue(health.GetComponent<VehicleDriver>().TryLeave(), "on en descend");

                v.Wreck.TakeDamage(200f);
                Click(4, "reparer:" + kind);
                Assert.AreEqual(1f, v.Wreck.Model.Health / v.Wreck.maxHealth, 0.001f, "réparé");
                Click(4, "exploser:" + kind);
                panel.Close();
                float limit = Time.realtimeSinceStartup + 20f;
                while (!v.Wreck.Exploded && Time.realtimeSinceStartup < limit) yield return null;
                Assert.IsTrue(v.Wreck.Exploded, kind + " explose");
                Click(4, "reparer:" + kind);
                yield return null; yield return null; yield return null;
                Assert.IsFalse(v.Wreck.Exploded, "remis à neuf");
                panel.Close();
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator Vehicles_ComeToAMapWithoutAny([Values("Utopia", "Urban", "Slice")] string scene)
        {
            Assert.IsNotNull(Db.placeholders.carModel, "modèle R-79 non assigné"); Assert.IsNotNull(Db.placeholders.helicopterModel, "modèle HX-47 non assigné");
            yield return Play(scene);
            Assert.IsNull(Find(VehicleKind.Car), "précondition");
            Click(4, "vehicules:creer");
            yield return null;
            string said = Status;
            panel.Close();
            Debug.Log($"{scene} : {said}");
            var driver = health.GetComponent<VehicleDriver>();
            Assert.IsNotNull(driver, said);
            foreach (var kind in new[] { VehicleKind.Car, VehicleKind.Helicopter })
            {
                var v = Find(kind);
                Assert.IsNotNull(v, $"{kind} : {said}");
                yield return new WaitForSeconds(0.3f);
                driver.Enter(v);
                Assert.AreSame(v, Vehicle.Occupied, kind + " : on y monte");
                yield return new WaitForSeconds(0.3f);
                Assert.IsTrue(driver.TryLeave(), $"{kind} : on en descend — {string.Join(" | ", Object.FindObjectsByType<Text>(FindObjectsInactive.Exclude).Where(t => t.transform.parent != null && t.transform.parent.name == "VehiclePrompt").Select(t => t.text))} ; posé {v.Landed}, au sol {v.OnReachableGround}, à {v.transform.position}");
                yield return null;
            }
        }

        // ------------------------------------------------------------------ ennemis

        [UnityTest, Timeout(240000)]
        public IEnumerator Enemies_EveryTypeSpawns_AndWavesObey()
        {
            yield return Play("Utopia");
            Click(5, "vague:suivante"); Click(5, "vague:arreter"); // terrain vide
            foreach (var data in Db.enemies.Where(e => e != null))
            {
                Click(5, $"ennemi:{data.id}:1");
                Assert.AreEqual(1, waves.AliveCount, data.id + " : " + Status);
                Assert.AreSame(data, waves.Alive[0].Data);
                Click(5, $"ennemi:{data.id}:5");
                Assert.AreEqual(6, waves.AliveCount, data.id + " : " + Status);
                Click(5, "ennemis:tuer");
                Assert.AreEqual(0, waves.AliveCount, data.id);
                panel.Close();
                yield return null;
            }
            for (int i = 0; i < 2; i++) Click(5, "vague:plus");
            Click(5, "vague:aller"); // 5 + 2
            Assert.AreEqual(7, waves.CurrentWave);
            panel.Close();
            int started = 0; waves.WaveStarted += w => started = w;
            float limit = Time.realtimeSinceStartup + 40f;
            while (started == 0 && Time.realtimeSinceStartup < limit) yield return null;
            Assert.AreEqual(7, started); Assert.Greater(waves.AliveCount, 1);
            Click(5, "vague:suivante");
            Assert.AreEqual(8, waves.CurrentWave); Assert.AreEqual(0, waves.AliveCount, "terrain vidé");
            Click(5, "vague:arreter"); Assert.IsFalse(waves.Running);
            panel.Close();
            yield return new WaitForSeconds(Db.waveConfig.intermissionSeconds + 1.5f);
            Assert.AreEqual(0, waves.AliveCount, "plus aucune vague");
            Click(5, "vague:reprendre"); Assert.IsTrue(waves.Running); Assert.AreEqual(8, waves.CurrentWave);
            panel.Close();
            yield return null;
        }

        // ------------------------------------------------------------------ joueur

        [UnityTest, Timeout(120000)]
        public IEnumerator Player_InvincibleHealCreditsGauges_AndEverythingAtOnce()
        {
            yield return Play("Slice");
            health.incomingMult = 1f; health.shield = null;
            health.TakeDamage(30f);
            Click(6, "joueur:soin"); Assert.AreEqual(health.MaxHealth, health.Health);
            Click(6, "joueur:invincible"); health.TakeDamage(1e6f); Assert.AreEqual(health.MaxHealth, health.Health);
            Click(6, "joueur:invincible"); health.TakeDamage(10f); Assert.Less(health.Health, health.MaxHealth);
            int money = meta.Data.money;
            Click(6, "joueur:credits"); Assert.AreEqual(money + 100000, meta.Data.money);
            var model = health.GetComponent<LoadoutController>().Model;
            Click(6, "joueur:points"); foreach (string key in model.Selected) Assert.IsTrue(model.IsReady(key), key);

            Button("tout").onClick.Invoke();
            Assert.IsTrue(health.invincible && thrower.Unlimited && weapon.infiniteAmmo);
            Assert.AreEqual(health.MaxHealth, health.Health);
            Assert.IsFalse(powerups.Transformed, "les armes restent utilisables");
            foreach (var p in Db.powerUps.Where(p => p != null && !p.isInstant && p.id != BeastForm.Id)) Assert.IsTrue(powerups.IsActive(p.id), p.id);
        }

        // ------------------------------------------------------------------ écran tactile et raccourcis

        [UnityTest, Timeout(120000)]
        public IEnumerator Panel_FitsEveryScreen([Values(1920, 2340, 2400)] int width)
        {
            yield return Play("Slice");
            panel.Open(); panel.Show(5);
            var cam = Camera.main;
            var rt = new RenderTexture(width, 1080, 24);
            cam.targetTexture = rt;
            var canvas = panel.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 1f;
            yield return null; yield return null;
            Canvas.ForceUpdateCanvases();
            var corners = new Vector3[4];
            foreach (string name in new[] { "Box", "Dev:tout", "Dev:fermer", "Status" })
            {
                ((RectTransform)panel.GetComponentsInChildren<Transform>().First(t => t.name == name)).GetWorldCorners(corners);
                Vector2 low = cam.WorldToScreenPoint(corners[0]), high = cam.WorldToScreenPoint(corners[2]);
                Assert.IsTrue(low.x >= width * 0.07f && high.x <= width * 0.93f && low.y >= 1080 * 0.05f && high.y <= 1080f, $"{name} {low} {high}");
            }
            cam.targetTexture = null;
            Object.Destroy(rt);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Phone_TheTagCoversNothing([ValueSource(typeof(TouchScreenStates), nameof(TouchScreenStates.All))] string state)
        {
            var layout = new TouchLayoutPlayTests();
            DevMode.Enter(Db);
            layout.Plug();
            try
            {
                yield return layout.NothingOverlaps(state);
                Assert.IsNotNull(GameObject.Find("DevTag"), "étiquette mesurée");
            }
            finally { layout.Unplug(); }
        }

        [Test]
        public void F1_IsFree()
        {
            var manager = UnityEditor.ShortcutManagement.ShortcutManager.instance;
            // Ces trois-là ne valent que dans leur propre fenêtre (Shader Graph, Search) ou outil (Terrain), pas dans la fenêtre de jeu.
            var elsewhere = new[] { "ShaderGraph/", "Terrain/", "Search/" };
            var taken = manager.GetAvailableShortcutIds().Where(id => !elsewhere.Any(id.StartsWith) && manager.GetShortcutBinding(id).keyCombinationSequence.Any(k => k.keyCode == KeyCode.F1 && k.modifiers == 0)).ToArray();
            Assert.IsEmpty(taken, "F1 déjà pris par l'éditeur : " + string.Join(", ", taken));
        }
    }

    /// Captures à lancer à la main → tools/work/cap/mode-dev-*.png
    [Explicit]
    public class DevModeCaptures
    {
        const string Out = "tools/work/cap";

        [UnityTest, Timeout(600000)]
        public IEnumerator All([Values(1920, 2340)] int width)
        {
            Directory.CreateDirectory(Out);
            Time.timeScale = 1f;
            string size = width == 1920 ? "pc" : "telephone";
            var screen = width == 1920 ? null : InputSystem.AddDevice<Touchscreen>();
            var db = UnityEditor.AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
            Assert.IsNotNull(MetaProgress.PathOverride);
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Home.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null;
            Redirect(width);
            yield return Home($"mode-dev-accueil-eteint-{size}");
            var button = Object.FindAnyObjectByType<UIDocument>().rootVisualElement.Q<UnityEngine.UIElements.Button>("dev-button");
            using (var submit = NavigationSubmitEvent.GetPooled()) { submit.target = button; button.SendEvent(submit); }
            yield return Home($"mode-dev-accueil-actif-{size}");
            Assert.IsTrue(DevMode.Active);

            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Utopia.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null;
            var panel = Object.FindAnyObjectByType<DevPanel>();
            var waves = Object.FindAnyObjectByType<WaveManager>();
            waves.StopWaves();
            yield return new WaitForSeconds(1.5f);
            yield return Shot($"mode-dev-jeu-{size}", width);
            panel.Open();
            for (int i = 0; i < DevPanel.Tabs.Length; i++) { panel.Show(i); yield return Shot($"mode-dev-panneau-{i + 1}-{size}", width); }
            foreach (string id in new[] { "vehicules:creer", "ennemi:" + db.enemies.First(e => e != null).id + ":5" })
            {
                panel.Show(id.StartsWith("ennemi") ? 5 : 4);
                panel.GetComponentsInChildren<UIButton>().First(b => b.name == "Dev:" + id).onClick.Invoke();
                yield return null;
            }
            panel.Close();
            yield return new WaitForSeconds(0.6f);
            yield return Shot($"mode-dev-jeu-vehicules-ennemis-{size}", width);
            DevMode.Exit();
            if (screen != null) InputSystem.RemoveDevice(screen);
            Time.timeScale = 1f;
        }

        static RenderTexture ui, world;

        /// L'accueil est dessiné dans une image, avec une copie des réglages : ceux du projet restent intacts.
        static void Redirect(int width)
        {
            var document = Object.FindAnyObjectByType<UIDocument>();
            ui = new RenderTexture(width, 1080, 24, RenderTextureFormat.ARGB32); world = new RenderTexture(width, 1080, 24);
            var settings = Object.Instantiate(document.panelSettings);
            settings.targetTexture = ui; settings.clearColor = true; settings.colorClearValue = Color.clear;
            document.panelSettings = settings;
            Camera.main.targetTexture = world;
        }

        static IEnumerator Home(string name)
        {
            yield return new WaitForSeconds(1.2f);
            yield return GameCaptures.HomeShot(name, ui, world);
        }

        static IEnumerator Shot(string name, int width)
        {
            var cam = Camera.main;
            var rt = new RenderTexture(width, 1080, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude).Where(c => c.isRootCanvas).ToArray();
            foreach (var c in canvases) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = cam.nearClipPlane + 0.01f; }
            yield return null; yield return null;
            foreach (var t in Object.FindObjectsByType<Text>(FindObjectsInactive.Exclude)) t.SetAllDirty();
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(width, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, 1080), 0, 0); tex.Apply();
            RenderTexture.active = null; cam.targetTexture = null;
            foreach (var c in canvases) if (c != null) c.renderMode = RenderMode.ScreenSpaceOverlay;
            File.WriteAllBytes($"{Out}/{name}.png", tex.EncodeToPNG());
            Object.Destroy(rt); Object.Destroy(tex);
        }
    }
}
#endif
