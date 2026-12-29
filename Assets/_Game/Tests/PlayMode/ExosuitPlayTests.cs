using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Runtime.PlayTests
{
    /// Le robot EXOSUIT MK-II dans l'arène Slice : appel, montée, tir, poing, fins possibles.
    public class ExosuitPlayTests
    {
        Keyboard keyboard;
        InputSettings.BackgroundBehavior background;
        InputSettings.EditorInputBehaviorInPlayMode editor;
        PlayerMotor motor;
        PlayerHealth health;
        WeaponController weapon;
        WaveManager waves;
        PlayerMount mount;
        ExosuitPilot pilot;

        [SetUp]
        public void Plug()
        {
            Time.timeScale = 1f;
            TestPulse.Begin();
            var s = InputSystem.settings;
            background = s.backgroundBehavior; editor = s.editorInputBehaviorInPlayMode;
            s.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            s.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();
        }

        [TearDown]
        public void Unplug()
        {
            Time.timeScale = 1f;
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editor;
        }

        IEnumerator Load()
        {
            SceneManager.LoadScene("Slice");
            yield return null; yield return null;
            motor = Object.FindAnyObjectByType<PlayerMotor>();
            health = motor.GetComponent<PlayerHealth>();
            weapon = Object.FindAnyObjectByType<WeaponController>();
            waves = Object.FindAnyObjectByType<WaveManager>();
            waves.enabled = false; waves.StopAllCoroutines();
            foreach (var barrel in Object.FindObjectsByType<ExplosiveBarrel>(FindObjectsInactive.Exclude)) Object.Destroy(barrel.gameObject);
            var view = motor.GetComponent<PlayerViewController>();
            mount = PlayerMount.For(motor, motor.GetComponent<PlayerLook>(), health, weapon, view, motor.GetComponent<PlayerDance>(), motor.GetComponentInChildren<PlayerAvatar>());
            pilot = motor.GetComponent<ExosuitPilot>();
            if (pilot == null) pilot = ExosuitPilot.Install(motor, health, weapon, mount, waves, Object.FindAnyObjectByType<HudController>(), null);
            yield return new WaitForSeconds(0.2f);
        }

        void Press(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));

        IEnumerator Tap(Key key)
        {
            Press(key); yield return null; yield return null;
            Press(); yield return null; yield return null;
        }

        void Teleport(Vector3 at)
        {
            var body = motor.GetComponent<CharacterController>();
            body.enabled = false; motor.transform.position = at + Vector3.up * 0.05f; body.enabled = true;
        }

        IEnumerator CallAndBoard()
        {
            Assert.IsTrue(pilot.TryCall(), "le robot doit arriver");
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(Exosuit.Phase.Ready, pilot.Suit.State);
            Teleport(pilot.Suit.transform.position + Vector3.left * 1.4f);
            yield return null;
            yield return Tap(Key.Tab);
            Assert.IsTrue(pilot.IsPiloting, "Tab doit faire monter");
        }

        void AssertOnFoot()
        {
            Assert.IsFalse(pilot.IsPiloting);
            Assert.IsFalse(mount.IsMounted);
            Assert.IsTrue(PlayerMount.Carrier == null);
            Assert.IsNull(health.Armor);
            Assert.IsTrue(motor.enabled && weapon.enabled && motor.GetComponent<CharacterController>().enabled);
        }

        EnemyHealth SpawnAt(Vector3 at)
        {
            var data = GameContext.Instance.database.enemies.First(e => e != null && !e.melee && e.id != "shielder" && e.armor <= 0f && e.id != "boss");
            var enemy = Object.FindAnyObjectByType<EnemySpawner>().Spawn(data, at, 1);
            var alive = typeof(WaveManager).GetField("alive", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            ((System.Collections.Generic.List<EnemyHealth>)alive.GetValue(waves)).Add(enemy);
            return enemy;
        }

        /// Une touche chiffrée = une seule action : gadgets, danses et Série de points se partagent 0 à 9.
        [Test]
        public void DigitKeys_TriggerOnlyOneAction()
        {
            var go = new GameObject("Touches");
            go.SetActive(false);
            var bridge = go.AddComponent<PlayerInputBridge>();
            const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var field = typeof(PlayerInputBridge).GetField("map", Hidden);
            if (field.GetValue(bridge) == null) typeof(PlayerInputBridge).GetMethod("Awake", Hidden).Invoke(bridge, null);
            var seen = new System.Collections.Generic.Dictionary<string, string>();
            foreach (var binding in ((UnityEngine.InputSystem.InputActionMap)field.GetValue(bridge)).bindings)
            {
                if (!System.Text.RegularExpressions.Regex.IsMatch(binding.path ?? "", "^<Keyboard>/[0-9]$")) continue;
                Assert.IsFalse(seen.TryGetValue(binding.path, out var other), $"{binding.path} : {other} et {binding.action}");
                seen[binding.path] = binding.action;
            }
            Assert.AreEqual(10, seen.Count);
            Object.DestroyImmediate(go);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Call_Board_Walk_ThenLeave()
        {
            yield return Load();
            yield return CallAndBoard();
            Assert.IsFalse(weapon.enabled);
            Assert.IsFalse(mount.Board(mount.transform), "pas de cumul avec une autre monture");
            var from = pilot.Suit.transform.position;
            Press(Key.W); yield return new WaitForSeconds(1.2f); Press(); yield return null;
            float walked = Vector3.Distance(from, pilot.Suit.transform.position);
            Assert.That(walked, Is.InRange(1.5f, 5.5f), "ni immobile, ni plus vite qu'un sprint");
            bool finished = false;
            pilot.Finished += () => finished = true;
            yield return Tap(Key.Tab);
            AssertOnFoot();
            Assert.IsTrue(finished);
            Assert.IsFalse(pilot.TryCall(), "un seul par vague");
            yield return new WaitForSeconds(3.5f);
            Assert.IsNull(Object.FindAnyObjectByType<Exosuit>(), "le robot éteint disparaît");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator CannonAndPunch_HurtEnemies_AndPauseCutsFire()
        {
            yield return Load();
            yield return CallAndBoard();
            var suit = pilot.Suit;
            var enemy = SpawnAt(suit.transform.position + Quaternion.Euler(0f, suit.AimYaw, 0f) * Vector3.forward * 2.2f);
            enemy.GetComponent<EnemyController>().Suppress(60f);
            int hp = enemy.Health;
            yield return Tap(Key.X);
            yield return new WaitForSeconds(0.8f);
            Assert.Less(enemy.Health, hp, "le poing doit blesser");
            yield return new WaitForSeconds(2.5f);

            float before = suit.Model.Heat;
            Press(Key.E); yield return new WaitForSeconds(0.5f);
            Assert.Greater(suit.Model.Heat, before, "E doit tirer");
            Time.timeScale = 0f;
            yield return null; yield return null;
            float heat = suit.Model.Heat, left = suit.Model.TimeLeft;
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual(heat, suit.Model.Heat);
            Assert.AreEqual(left, suit.Model.TimeLeft);
            Time.timeScale = 1f;
            Press();

            // canon : cible à 8 m, visée posée par le test
            var target = SpawnAt(suit.transform.position + Quaternion.Euler(0f, suit.AimYaw, 0f) * Vector3.forward * 8f);
            target.GetComponent<EnemyController>().Suppress(60f);
            pilot.enabled = false;
            yield return null;
            var eye = suit.transform.position + Vector3.up * 2.5f;
            suit.AimRay = new Ray(eye, target.transform.position + Vector3.up - eye);
            suit.FireHeld = true;
            yield return new WaitForSeconds(3f);
            Assert.IsTrue(target.IsDead, "le canon doit tuer un ennemi de base");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Destroyed_EjectsThePilotAlive_ThenExplodes()
        {
            yield return Load();
            yield return CallAndBoard();
            var suit = pilot.Suit;
            float hp = health.Health;
            health.TakeDamage(100f, Vector3.zero);
            Assert.AreEqual(hp, health.Health, "le blindage encaisse à la place du joueur");
            Assert.AreEqual(1f - 100f / StreakRules.Power.robotArmour, suit.Armour, 0.01f);
            health.TakeDamage(5000f, Vector3.zero);
            yield return null; yield return null;
            AssertOnFoot();
            Assert.AreEqual(hp, health.Health, 0.01f, "éjecté vivant");
            Assert.IsFalse(suit.Wreck.Exploded, "le temps de s'écarter");
            Teleport(suit.transform.position + Vector3.left * 9f);
            float limit = Time.time + 6f;
            while (!suit.Wreck.Exploded && Time.time < limit) yield return null;
            Assert.IsTrue(suit.Wreck.Exploded);
            Assert.Greater(health.Health, 0f);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator BatteryEmpty_PutsThePlayerBackOnFoot()
        {
            yield return Load();
            yield return CallAndBoard();
            Press(Key.W);
            Time.timeScale = 5f;
            float limit = Time.time + ExosuitModel.Seconds + 3f;
            while (pilot.IsPiloting && Time.time < limit) yield return null;
            Time.timeScale = 1f;
            Press();
            AssertOnFoot();
        }

        /// Endurance, à lancer à la main : le blocage du 29/12 n'apparaissait qu'une fois sur plusieurs.
        [UnityTest, Explicit, Timeout(400000)]
        public IEnumerator BatteryEmpty_FifteenTimes()
        {
            for (int i = 0; i < 15; i++) yield return BatteryEmpty_PutsThePlayerBackOnFoot();
        }

        /// Mourir pendant la dernière image d'une partie ne doit pas geler la suivante.
        [UnityTest, Timeout(60000)]
        public IEnumerator DyingWhileTheSceneReloads_DoesNotFreezeTheNewGame()
        {
            yield return Load();
            SceneManager.LoadScene("Slice"); // l'écran arrive 1,6 s après la mort : il peut tomber pile sur ce chargement
            Object.FindAnyObjectByType<HudController>().ShowDeathScreen();
            Assert.AreEqual(0f, Time.timeScale, "l'écran de fin a gelé le temps");
            yield return null; yield return null; yield return null;
            Assert.AreEqual(1f, Time.timeScale, "la nouvelle partie doit démarrer");
        }

        /// Obtention réelle : carte choisie dans une sauvegarde isolée, points, touche 6, une fois par vague.
        [UnityTest, Timeout(60000)]
        public IEnumerator Streak_CallsTheRobot_OncePerWave_AndItsKillsDoNotChain()
        {
            Assert.IsNotNull(MetaProgress.PathOverride, "jamais la vraie sauvegarde");
            var save = new Game.Data.Save.SaveData();
            save.selectedLoadout[0] = "exosuit";
            System.IO.File.WriteAllText(MetaProgress.PathOverride, Game.Data.Save.SaveMigration.ToJson(save));
            yield return Load();
            System.IO.File.Delete(MetaProgress.PathOverride);
            Assert.IsNotNull(GameContext.Instance.database.placeholders.exosuitModel, "modèle du robot non assigné");
            var model = motor.GetComponent<LoadoutController>().Model;
            for (int i = 0; i < 19; i++) model.OnKill();
            yield return Tap(Key.Digit6);
            Assert.IsNull(pilot.Suit, "1 900 points ne suffisent pas");
            model.OnKill();
            mount.Locked = true;
            yield return Tap(Key.Digit6);
            Assert.IsNull(pilot.Suit);
            Assert.IsTrue(model.IsReady("exosuit"), "refusé : les points restent");
            mount.Locked = false;
            yield return Tap(Key.Digit6);
            Assert.IsNotNull(pilot.Suit, "2 000 points : la touche 6 l'appelle");
            Assert.AreEqual(0f, model.Fill("exosuit"));
            for (int i = 0; i < 25; i++) model.OnKill();
            Assert.IsFalse(model.IsReady("exosuit"), "une seule fois par vague");
            Time.timeScale = 5f;
            for (float t = 0f; t < 60f && pilot.Suit != null; t += Time.deltaTime) yield return null;
            Time.timeScale = 1f;
            Assert.IsNull(pilot.Suit, "sans pilote il repart seul");
            Assert.AreEqual(0f, model.Fill("exosuit"), "la jauge repart de zéro");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator NoRoom_OrLocked_RefusesWithoutSpending()
        {
            yield return Load();
            mount.Locked = true;
            Assert.IsFalse(pilot.TryCall(), "transformé : refusé");
            mount.Locked = false;
            var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roof.transform.position = motor.transform.position + Vector3.up * 3.6f;
            roof.transform.localScale = new Vector3(30f, 0.3f, 30f);
            Physics.SyncTransforms();
            Assert.IsFalse(pilot.TryCall(), "sous un toit : refusé");
            Assert.IsNull(pilot.Suit);
            Object.Destroy(roof);
            yield return null; yield return null;
            Assert.IsTrue(pilot.TryCall(), "le refus ne compte pas comme l'appel de la vague");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator UnusedRobot_LeavesByItself()
        {
            yield return Load();
            bool finished = false;
            pilot.Finished += () => finished = true;
            Assert.IsTrue(pilot.TryCall());
            Time.timeScale = 5f;
            yield return new WaitForSecondsRealtime((ExosuitModel.WaitSeconds + 6f) / 5f);
            Time.timeScale = 1f;
            yield return null;
            Assert.IsTrue(Object.FindAnyObjectByType<Exosuit>() == null, "personne ne monte : il repart");
            Assert.IsTrue(finished);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator Death_NearTheRobot_ForbidsBoarding()
        {
            yield return Load();
            Assert.IsTrue(pilot.TryCall());
            yield return new WaitForSecondsRealtime(2f);
            Teleport(pilot.Suit.transform.position + Vector3.left * 1.4f);
            health.DisableSecondWind();
            health.TakeDamage(1000000f);
            yield return null;
            yield return Tap(Key.Tab); // l'écran de fin a gelé le temps
            Assert.IsFalse(pilot.IsPiloting, "mort : on ne monte plus");
            pilot.Board();
            Assert.IsFalse(pilot.IsPiloting);
            Assert.IsTrue(PlayerMount.Carrier == null);
        }
    }
}
