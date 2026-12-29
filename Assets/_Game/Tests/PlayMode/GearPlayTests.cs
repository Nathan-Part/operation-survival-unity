#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using Game.Data;
using Game.Data.Rules;
using Game.Data.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Runtime.PlayTests
{
    /// Personnages, masques et costumes : effets réels en partie, ancienne sauvegarde, boutique. Sauvegarde isolée.
    public class GearPlayTests
    {
        [SetUp] public void Prepare() { Time.timeScale = 1f; DevMode.Exit(); TestPulse.Begin(); }
        [TearDown] public void Clean() { Time.timeScale = 1f; Time.captureDeltaTime = 0f; if (File.Exists(MetaProgress.PathOverride)) File.Delete(MetaProgress.PathOverride); }

        internal static SaveData Dressed(string hero, string helmet, string costume)
        {
            var save = new SaveData { selectedCharacterId = hero, money = 5000 };
            if (!save.ownedCharacters.Contains(hero)) save.ownedCharacters.Add(hero);
            foreach (var id in new[] { helmet, costume }) if (!save.ownedAccessories.Contains(id)) save.ownedAccessories.Add(id);
            save.equipped["helmet"] = helmet; save.equipped["costume"] = costume;
            return save;
        }

        static SaveData OnDisk => SaveMigration.FromJson(File.ReadAllText(MetaProgress.PathOverride));

        [UnityTest, Timeout(180000)]
        public IEnumerator InGame_StatsAreReal()
        {
            float[] jumps = new float[2];
            var heroes = new[] { "perso:blue-soldier", "perso:croa" };
            for (int i = 0; i < 2; i++)
            {
                yield return PetShopPlayTests.Load("Slice", Dressed(heroes[i], "helm:none", "cost:none"));
                Object.FindAnyObjectByType<WaveManager>().StopWaves();
                var motor = Object.FindAnyObjectByType<PlayerMotor>();
                yield return new WaitForSeconds(0.5f);
                Assert.AreEqual(i == 0 ? 100f : 85f, motor.GetComponent<PlayerHealth>().MaxHealth, 0.01f);
                Time.captureDeltaTime = 1f / 120f;
                float ground = motor.transform.position.y;
                motor.RequestJump();
                for (int f = 0; f < 150; f++) { yield return null; jumps[i] = Mathf.Max(jumps[i], motor.transform.position.y - ground); }
                Time.captureDeltaTime = 0f;
            }
            Assert.AreEqual(1.25f, jumps[1] / jumps[0], 0.06f, "hauteur de saut de Croâ");

            // Titane en Chevalier complet : 20 + 10 + 4 % de résistance, ramenés au plafond de 30 % ; recharge et visée du masque Lion ensuite.
            yield return PetShopPlayTests.Load("Slice", Dressed("perso:titane", "helm:chevalier", "cost:chevalier"));
            Object.FindAnyObjectByType<WaveManager>().StopWaves();
            var health = Object.FindAnyObjectByType<PlayerHealth>();
            var total = GearRules.Total(GearCatalog.Config, "perso:titane", "helm:chevalier", "cost:chevalier");
            Assert.AreEqual(0.30f, total.resistance, 1e-4f);
            Assert.AreEqual(120f, health.MaxHealth, 0.01f);
            yield return new WaitForSeconds(0.2f);
            health.shield = null; health.incomingMult = 1f; // sans bouclier de départ ni difficulté : seule la résistance compte
            float before = health.Health;
            health.TakeDamage(20f);
            Assert.AreEqual(20f * (1f - total.resistance), before - health.Health, 0.05f);

            yield return PetShopPlayTests.Load("Slice", Dressed("perso:robot", "helm:lion", "cost:camo"));
            var weapon = Object.FindAnyObjectByType<WeaponController>();
            Assert.AreEqual(145f, Object.FindAnyObjectByType<PlayerHealth>().MaxHealth, 0.01f, "140 + Camo 5, sans bonus d'ensemble");
            Assert.AreEqual(weapon.Weapon.reload * 0.92f, weapon.ReloadSeconds, 1e-4f);
            Assert.AreEqual(0.96f, weapon.spreadMult, 1e-4f);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator OldSentinelSave_PlaysAsLoneSoldierInHisColour()
        {
            var save = new SaveData { selectedCharacterId = "perso:guard" };
            save.ownedCharacters.Add("perso:guard");
            save.ownedPaints["perso:guard"] = new System.Collections.Generic.List<string> { "red" };
            save.selectedPaints["perso:guard"] = "red";
            yield return PetShopPlayTests.Load("Slice", save);
            Object.FindAnyObjectByType<WaveManager>().StopWaves();
            yield return null;
            var root = Object.FindAnyObjectByType<PlayerAvatar>().VisualRoot;
            StringAssert.StartsWith("sentinel-suit", root.name);
            Assert.IsInstanceOf<RenderTexture>(ModelPainter.BaseTexture(root.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial), "costume peint");
            var mask = root.GetComponentInChildren<MaskedHead>(true);
            Assert.IsInstanceOf<RenderTexture>(ModelPainter.BaseTexture(mask.GetComponentInChildren<Renderer>(true).sharedMaterial), "casque peint");
            var head = root.GetComponentsInChildren<Transform>(true).First(t => t.name == SuitedModel.HeadName);
            Assert.IsTrue(head.GetComponentsInChildren<Renderer>(true).All(r => !r.enabled), "tête cachée");
            Assert.AreEqual("perso:blue-soldier", Object.FindAnyObjectByType<MetaProgress>().Data.selectedCharacterId);
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Shop_ShowsStatsAndSet_AndBuys()
        {
            var save = Dressed("perso:blue-soldier", "helm:lion", "cost:none");
            yield return PetShopPlayTests.Load("Home", save);
            Object.FindAnyObjectByType<HomeController>().OpenPanel("shop");
            yield return new WaitForSeconds(0.4f);
            var root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            PetShopPlayTests.Click(root.Q("shop-tab-accessories"));
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual("LION D'OR", root.Q<Label>("shop-acc-name").text);
            StringAssert.Contains("+2 régén.", root.Q<Label>("shop-acc-stats").text);
            StringAssert.Contains("+8 % recharge", root.Q<Label>("shop-acc-stats").text);
            StringAssert.Contains("avec le costume assorti", root.Q<Label>("shop-acc-set").text);
            var head = Object.FindObjectsByType<MaskedHead>(FindObjectsInactive.Exclude).First();
            Assert.AreEqual(MaskedHead.CoveredScale, head.transform.parent.localScale.x, 1e-3f, "tête cachée dans l'accueil");

            PetShopPlayTests.Click(root.Q("shop-acc-subtab-costume")); yield return new WaitForSeconds(0.2f);
            root.Q<ScrollView>("shop-acc-grid").ScrollTo(root.Q("cost:lion")); yield return null; yield return null;
            PetShopPlayTests.Click(root.Q("cost:lion")); yield return new WaitForSeconds(0.2f);
            StringAssert.StartsWith("✓ ENSEMBLE LION D'OR", root.Q<Label>("shop-acc-set").text);
            PetShopPlayTests.Click(root.Q("shop-acc-buy")); yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(3000, OnDisk.money);
            CollectionAssert.Contains(OnDisk.ownedAccessories, "cost:lion");
            if (OnDisk.equipped["costume"] != "cost:lion") { PetShopPlayTests.Click(root.Q("shop-acc-equip")); yield return new WaitForSeconds(0.2f); }
            Assert.AreEqual("cost:lion", OnDisk.equipped["costume"]);

            // Fiche du personnage : résistance et saut affichés.
            PetShopPlayTests.Click(root.Q("shop-tab-player")); yield return new WaitForSeconds(0.3f);
            Assert.AreEqual("0 %", root.Q<Label>("stat-cresist-value").text);
            Assert.AreEqual("1.00×", root.Q<Label>("stat-cjump-value").text.Replace(',', '.'));
        }
    }
}
#endif
