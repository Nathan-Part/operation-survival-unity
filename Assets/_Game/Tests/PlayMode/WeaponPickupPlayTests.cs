#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using Game.Data;
using Game.Data.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    /// Arme prise sur un cadavre, dans la vraie scène : l'arme vue à la 1re personne, celle de la 3e et la surchauffe suivent.
    public class WeaponPickupPlayTests
    {
        const string Button = "Button_Prendre";

        Keyboard keyboard; Touchscreen screen;
        InputSettings.BackgroundBehavior background;
        InputSettings.EditorInputBehaviorInPlayMode editor;
        PlayerHealth health; WaveManager waves; WeaponController weapon; PlayerViewController view; MetaProgress meta;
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
        }

        [TearDown]
        public void Clean()
        {
            DevMode.Exit();
            Time.timeScale = 1f;
            InputSystem.RemoveDevice(keyboard);
            if (screen != null) InputSystem.RemoveDevice(screen);
            screen = null;
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editor;
        }

        IEnumerator Play(bool dev, bool touch)
        {
            Assert.IsNotNull(MetaProgress.PathOverride, "sauvegarde du joueur protégée");
            if (touch) screen = InputSystem.AddDevice<Touchscreen>();
            if (dev) DevMode.Enter(Db);
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/Slice.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null; yield return null;
            health = Object.FindAnyObjectByType<PlayerHealth>(); waves = Object.FindAnyObjectByType<WaveManager>();
            weapon = Object.FindAnyObjectByType<WeaponController>(); meta = Object.FindAnyObjectByType<MetaProgress>();
            view = health.GetComponent<PlayerViewController>();
            waves.StopWaves();
            health.incomingMult = 0f;
            view.SetMode(ViewMode.First);
        }

        /// Un vrai ennemi portant cette arme, tué à côté du joueur. Aucun type ne porte encore la mitrailleuse : on la donne à une copie.
        IEnumerator Corpse(string weaponId)
        {
            var data = Db.enemies.FirstOrDefault(e => e != null && EnemyWeaponDrop.ForEnemy(e) == weaponId);
            if (data == null)
            {
                data = Object.Instantiate(Db.enemies.First(e => e != null && e.id == "shooter"));
                data.weapon = Db.weapons.First(w => w != null && w.id == weaponId);
            }
            var enemy = waves.SpawnExtra(data, health.transform.position + health.transform.right * 1.5f);
            Assert.IsNotNull(enemy, "ennemi non créé");
            yield return null;
            enemy.Kill();
            yield return null;
            enemy.transform.position = health.transform.position + health.transform.right * 1.5f;
        }

        IEnumerator PressG()
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.G)); yield return null; yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null; yield return null;
        }

        IEnumerator Tap()
        {
            var button = GameObject.Find("TouchControls").transform.Find(Button);
            Assert.IsNotNull(button, "aucun bouton tactile pour ramasser une arme");
            float limit = Time.realtimeSinceStartup + 2f;
            while (!Offered(button) && Time.realtimeSinceStartup < limit) yield return null;
            Assert.IsTrue(Offered(button), "proposé près du cadavre");
            var data = new PointerEventData(EventSystem.current);
            ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerDownHandler);
            yield return null; yield return null;
            ExecuteEvents.Execute(button.gameObject, data, ExecuteEvents.pointerUpHandler);
            yield return null; yield return null;
        }

        static bool Offered(Transform button) => button.GetComponent<CanvasGroup>().blocksRaycasts;

        void AssertHolds(string id)
        {
            var data = Db.weapons.First(w => w != null && w.id == id);
            Assert.AreEqual(id, weapon.Weapon.id, "arme tenue");
            Assert.AreEqual(1, Object.FindObjectsByType<ViewmodelController>(FindObjectsInactive.Include).Length, "une seule arme en vue 1re personne");
            var names = view.viewmodel.transform.Cast<Transform>().Select(t => t.name).ToArray();
            Assert.Contains(data.modelPrefab.name + "(Clone)", names, id + " : modèle de la vue 1re personne");
        }

        /// Tirs partis pendant une longue rafale, sans jamais recharger.
        IEnumerator Burst(System.Action<int> done)
        {
            int shots = 0;
            void Count() => shots++;
            weapon.infiniteAmmo = true;
            weapon.Fired += Count;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
            yield return new WaitForSeconds(3.6f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            weapon.Fired -= Count;
            yield return null; yield return null;
            done(shots);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator PickedUpWeapon_ChangesEverything([Values(false, true)] bool dev, [Values(false, true)] bool touch)
        {
            yield return Play(dev, touch);
            string chosen = meta.Data.selectedWeapon;
            var body = health.GetComponent<PlayerAvatar>();

            yield return Corpse("lmg");
            yield return touch ? Tap() : PressG();
            AssertHolds("lmg");
            Assert.IsTrue(view.viewmodel.gameObject.activeInHierarchy, "visible en 1re personne");
            Assert.IsNotNull(body.Holder);
            int shots = 0;
            yield return Burst(n => shots = n);
            Assert.That(shots, Is.InRange(18, 26), "mitrailleuse : bloquée 2 s après 20 tirs");

            // Rangée brûlante : la suivante ne garde ni la surchauffe ni la pause.
            yield return Corpse("smg");
            yield return touch ? Tap() : PressG();
            AssertHolds("smg");
            yield return Burst(n => shots = n);
            Assert.Greater(shots, 30, "une autre arme ne surchauffe pas");

            Assert.AreEqual(chosen, meta.Data.selectedWeapon, "le choix de l'armurerie ne change pas");
        }

        /// Le cas courant : partie commencée à la mitrailleuse, puis arme d'un ennemi.
        [UnityTest, Timeout(180000)]
        public IEnumerator StartedWithTheMachineGun_TheNextWeaponDoesNotOverheat()
        {
            string path = MetaProgress.PathOverride;
            MetaProgress.PathOverride = System.IO.Path.Combine(Application.temporaryCachePath, "ramassage-lmg.json");
            try
            {
                var save = new SaveData { selectedWeapon = "lmg" };
                save.ownedWeapons.Add("lmg");
                System.IO.File.WriteAllText(MetaProgress.PathOverride, SaveMigration.ToJson(save));
                yield return Play(false, false);
                AssertHolds("lmg");
                yield return Corpse("smg");
                yield return PressG();
                AssertHolds("smg");
                int shots = 0;
                yield return Burst(n => shots = n);
                Assert.Greater(shots, 30, "la surchauffe est restée");
            }
            finally
            {
                foreach (var m in Object.FindObjectsByType<MetaProgress>(FindObjectsInactive.Include)) Object.DestroyImmediate(m); // plus rien n'écrit ensuite
                MetaProgress.PathOverride = path;
            }
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator PickedUpInThirdPerson_StaysHidden_UntilTheViewChanges()
        {
            yield return Play(false, false);
            view.SetMode(ViewMode.Third);
            yield return Corpse("lmg");
            yield return PressG();
            AssertHolds("lmg");
            Assert.IsFalse(view.viewmodel.gameObject.activeInHierarchy, "pas d'arme flottante en 3e personne");
            view.SetMode(ViewMode.First);
            yield return null;
            Assert.IsTrue(view.viewmodel.gameObject.activeInHierarchy);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TouchButton_OnlyNearAWeapon()
        {
            yield return Play(false, true);
            yield return new WaitForSeconds(0.5f);
            var button = GameObject.Find("TouchControls").transform.Find(Button);
            Assert.IsNotNull(button, "aucun bouton tactile pour ramasser une arme");
            Assert.IsFalse(Offered(button), "rien à ramasser");
            yield return Corpse("smg");
            yield return Tap();
            AssertHolds("smg");
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(Offered(button), "déjà prise");
        }
    }
}
#endif
