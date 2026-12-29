#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Data;
using Game.Data.Rules;
using Game.Data.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Runtime.PlayTests
{
    /// Rayon Familiers dans la vraie scène d'accueil, puis niveaux et pouvoirs en partie. Sauvegarde isolée.
    public class PetShopPlayTests
    {
        [SetUp] public void Prepare() { Time.timeScale = 1f; DevMode.Exit(); TestPulse.Begin(); }
        [TearDown] public void Clean() { Time.timeScale = 1f; if (File.Exists(MetaProgress.PathOverride)) File.Delete(MetaProgress.PathOverride); }

        internal static IEnumerator Load(string scene, SaveData save)
        {
            Assert.IsNotNull(MetaProgress.PathOverride, "jamais la vraie sauvegarde");
            File.WriteAllText(MetaProgress.PathOverride, SaveMigration.ToJson(save));
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode($"Assets/_Game/Scenes/{scene}.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; yield return null; yield return null;
        }

        /// Prête pour la forme 2 du Chien robot et de la Créature.
        internal static SaveData Trained(int money = 5000)
        {
            var save = new SaveData { money = money };
            foreach (var id in new[] { "creature", "robot" }) save.pets[id] = new PetProgress { xp = 1150, killsBy = 50, killsWith = 75 };
            return save;
        }

        internal static void Click(VisualElement target)
        {
            Vector2 at = target.worldBound.center;
            var tree = target.panel.visualTree;
            using (var down = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, mousePosition = at, button = 0, clickCount = 1 })) tree.SendEvent(down);
            using (var up = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, mousePosition = at, button = 0, clickCount = 1 })) tree.SendEvent(up);
        }

        static SaveData OnDisk => SaveMigration.FromJson(File.ReadAllText(MetaProgress.PathOverride));
        static int Previews => Object.FindObjectsByType<PetGlow>(FindObjectsInactive.Exclude).Length;

        static IEnumerator OpenPets()
        {
            Object.FindAnyObjectByType<HomeController>().OpenPanel("shop");
            yield return new WaitForSeconds(0.4f);
            Click(Object.FindAnyObjectByType<UIDocument>().rootVisualElement.Q("shop-tab-pets"));
            yield return new WaitForSeconds(0.2f);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Shop_ShowsChoosesTurnsAndFreesTheModel()
        {
            yield return Load("Home", new SaveData { money = 500 });
            yield return OpenPets();
            var root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            Assert.AreEqual("CRÉATURE", root.Q<Label>("pets-name").text);
            Assert.AreEqual("NIVEAU 1", root.Q<Label>("pets-level").text);
            Assert.AreEqual(("30 %", "250", "30 s"), (root.Q<Label>("pets-bite").text, root.Q<Label>("pets-health").text, root.Q<Label>("pets-duration").text));
            Assert.AreEqual(1, Previews);
            Assert.IsFalse(root.Q<Button>("pets-evolve").enabledSelf);

            Click(root.Q("pet-robot")); yield return new WaitForSeconds(0.2f);
            Assert.AreEqual("CHIEN ROBOT", root.Q<Label>("pets-name").text);
            Assert.AreEqual(1, Previews, "un seul modèle à la fois");
            Click(root.Q("pets-action")); yield return null;
            Assert.AreEqual("robot", OnDisk.selectedPet);
            Assert.AreEqual("✓ CHOISI", root.Q<Button>("pets-action").text);
            Assert.AreEqual(500, OnDisk.money, "gratuit");

            // Série du familier absente : on choisit laquelle remplacer.
            Click(root.Q("pets-add")); yield return null; yield return null;
            Click(root.Q("pets-replace-mine")); yield return null;
            CollectionAssert.AreEqual(new[] { "turret", "dog", "airstrike" }, OnDisk.selectedLoadout);

            for (int i = 0; i < 20; i++)
            {
                Click(root.Q("shop-tab-weapons")); yield return null; yield return null;
                Assert.AreEqual(0, Previews, "modèle libéré en quittant l'onglet");
                Click(root.Q("shop-tab-pets")); yield return null; yield return null;
                Assert.AreEqual(1, Previews);
            }
            Object.FindAnyObjectByType<ShopScreenController>().Close();
            yield return null; yield return null;
            Assert.AreEqual(0, Previews);
            yield return OpenPets();
            Assert.AreEqual("CHIEN ROBOT", root.Q<Label>("pets-name").text, "le choix est gardé");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Shop_FingerTurnsThePet_AndATapMakesItAttack()
        {
            yield return Load("Home", new SaveData());
            yield return OpenPets();
            var shop = Object.FindAnyObjectByType<ShopScreenController>();
            var view = Object.FindAnyObjectByType<UIDocument>().rootVisualElement.Q("pets-view");
            var stage = shop.Pets.Stage;
            Vector2 at = view.worldBound.center + Vector2.left * view.worldBound.width * 0.2f;
            void Send(EventType type, Vector2 p)
            {
                var e = new Event { type = type, mousePosition = p, button = 0, clickCount = 1 };
                if (type == EventType.MouseDown) using (var x = PointerDownEvent.GetPooled(e)) view.panel.visualTree.SendEvent(x);
                else if (type == EventType.MouseUp) using (var x = PointerUpEvent.GetPooled(e)) view.panel.visualTree.SendEvent(x);
                else using (var x = PointerMoveEvent.GetPooled(e)) view.panel.visualTree.SendEvent(x);
            }
            float yaw = stage.Yaw;
            Send(EventType.MouseDown, at); Send(EventType.MouseDrag, at + Vector2.right * 120f); Send(EventType.MouseUp, at + Vector2.right * 120f);
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(yaw, stage.Yaw)), 30f);
            Assert.IsFalse(stage.Attacking);
            Send(EventType.MouseDown, at); Send(EventType.MouseUp, at);
            Assert.IsTrue(stage.Attacking);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Shop_Evolves_PaysOnce_AndTheOldLookCanComeBack()
        {
            yield return Load("Home", Trained());
            yield return OpenPets();
            var root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            Assert.IsTrue(root.Q<Button>("pets-evolve").enabledSelf);
            root.Q<ScrollView>("pets-scroll").ScrollTo(root.Q("pets-needs")); yield return null;
            Click(root.Q("pets-evolve")); yield return null;
            Assert.AreEqual((3500, 2), (OnDisk.money, OnDisk.pets["creature"].form), "enregistré avant l'animation");
            Assert.IsTrue(Object.FindAnyObjectByType<ShopScreenController>().Pets.Evolving);
            yield return new WaitForSecondsRealtime(4.3f);
            Assert.IsFalse(Object.FindAnyObjectByType<ShopScreenController>().Pets.Evolving);
            Assert.AreEqual("CRÉATURE ALPHA", root.Q<Label>("pets-name").text);
            Assert.AreEqual(3500, OnDisk.money);
            Click(root.Q("pet-form-1")); yield return null; yield return null;
            Assert.AreEqual("PRENDRE CET ASPECT", root.Q<Button>("pets-action").text);
            Click(root.Q("pets-action")); yield return null;
            Assert.AreEqual((2, 1), (OnDisk.pets["creature"].form, OnDisk.pets["creature"].look));
        }

        // --- En partie
        PetSession session; WaveManager waves; List<EnemyHealth> alive; PlayerMotor motor;

        IEnumerator Play(SaveData save)
        {
            save.selectedLoadout = new List<string> { "dog", "turret", "mine" };
            yield return Load("Slice", save);
            motor = Object.FindAnyObjectByType<PlayerMotor>();
            session = motor.GetComponent<PetSession>();
            Object.FindAnyObjectByType<WeaponController>().enabled = false; // seul le familier blesse
            waves = Object.FindAnyObjectByType<WaveManager>();
            waves.enabled = false; waves.StopAllCoroutines();
            alive = (List<EnemyHealth>)typeof(WaveManager).GetField("alive", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(waves);
            foreach (var barrel in Object.FindObjectsByType<ExplosiveBarrel>(FindObjectsInactive.Exclude)) Object.Destroy(barrel.gameObject);
            yield return new WaitForSeconds(0.3f);
        }

        EnemyHealth Spawn(Vector3 at, string id = "shooter")
        {
            var enemy = waves.SpawnExtra(GameContext.Instance.database.enemies.First(e => e != null && e.id == id), at);
            Assert.IsNotNull(enemy, "pas de sol ici");
            enemy.GetComponent<EnemyController>().Suppress(999f);
            return enemy;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Game_LevelGivesBiteHealthAndTime_AndXpIsKept()
        {
            var save = new SaveData(); save.pets["creature"] = new PetProgress { xp = 995 }; // à 5 du niveau 5
            yield return Play(save);
            motor.GetComponent<PlayerHealth>().incomingMult = 0f;
            var at = motor.transform.position + motor.transform.forward * 3f;
            var pet = session.Summon(at);
            Assert.AreEqual((4, 280f), (pet.Level, pet.MaxHp));
            Assert.AreEqual(30f, pet.TimeLeft, 0.2f);
            Assert.AreEqual(1.15f, pet.BiteMult, 1e-3f);
            var foe = Spawn(at + motor.transform.forward * 1.5f);
            int before = foe.Health; float limit = Time.time + 6f;
            while (foe != null && foe.Health == before && Time.time < limit) yield return null;
            Assert.AreEqual(Mathf.RoundToInt(StreakRules.Damage(foe, 0.3f, 30) * 1.15f), before - foe.Health, 1);
            foe.Kill();
            yield return null;
            Assert.AreEqual((5, 290f), (pet.Level, pet.MaxHp), "niveau gagné en pleine partie");
            Assert.AreEqual(1000, OnDisk.pets["creature"].xp);
            Assert.AreEqual(1, OnDisk.pets["creature"].killsWith);
            pet.Extend(0.1f);
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(pet != null && pet.Leaving, "il s'en va en une seconde, pas d'un coup");
            yield return new WaitForSeconds(1.2f);
            Assert.IsTrue(pet == null);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Game_CreaturePowers_LightningAndHowl_SpareTheBoss()
        {
            var save = Trained(); save.pets["creature"].xp = 4500; save.pets["creature"].form = 3;
            yield return Play(save);
            motor.GetComponent<PlayerHealth>().incomingMult = 0f;
            var at = motor.transform.position + motor.transform.forward * 3f;
            var tank = Spawn(at + motor.transform.forward * 1.5f, "tank");
            var near = Spawn(at + motor.transform.forward * 3.5f + motor.transform.right * 1.5f, "tank");
            var boss = Spawn(at - motor.transform.right * 4f, "boss");
            var pet = session.Summon(at);
            Assert.AreEqual(0.5f, tank.GetComponent<EnemyController>().SlowMult);
            Assert.AreEqual(1f, boss.GetComponent<EnemyController>().SlowMult, "le Boss résiste");
            Assert.AreEqual(40f, pet.TimeLeft, 0.2f);
            Assert.AreEqual(1.2f, pet.transform.localScale.x, 0.01f);
            int hp = near.Health, bossHp = boss.Health; float limit = Time.time + 12f;
            while (near.Health == hp && boss.Health == bossHp && Time.time < limit) yield return null;
            Assert.IsTrue(near.Health < hp || boss.Health < bossHp, "l'éclair touche les voisins");
            yield return new WaitForSeconds(Mathf.Max(0f, 4.2f - (40f - pet.TimeLeft)));
            Assert.AreEqual(1f, tank.GetComponent<EnemyController>().SlowMult, "le ralentissement s'arrête");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Game_RobotPowers_TrackerAndGuard_WithoutStacking()
        {
            var save = Trained(); save.selectedPet = "robot"; save.pets["robot"].form = 3;
            yield return Play(save);
            var health = motor.GetComponent<PlayerHealth>();
            health.shield = null;
            var pet = session.Summon(motor.transform.position + motor.transform.forward * 1.5f);
            var foe = Spawn(motor.transform.position + motor.transform.forward * 9f);
            yield return null; yield return null;
            Assert.AreEqual(1, Object.FindAnyObjectByType<PetTrackerView>().Shown);
            health.incomingMult = 1f; float hp = health.Health;
            health.TakeDamage(10f);
            Assert.AreEqual(8f, hp - health.Health, 0.01f, "20 % de moins");
            health.incomingMult = 0.5f; hp = health.Health;
            health.TakeDamage(10f);
            Assert.AreEqual(5f, hp - health.Health, 0.01f, "la meilleure protection, sans cumul");
            pet.Extend(0f);
            yield return new WaitForSeconds(0.2f);
            health.incomingMult = 1f; hp = health.Health;
            health.TakeDamage(10f);
            Assert.AreEqual(10f, hp - health.Health, 0.01f);
            Assert.AreEqual(0, Object.FindAnyObjectByType<PetTrackerView>().Shown);
        }
    }
}
#endif
