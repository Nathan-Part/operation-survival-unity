using System.Linq;
using Game.Data;
using Game.Data.Rules;
using Game.Data.Save;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Runtime.Tests
{
    /// Niveaux, achat, choix et évolution des familiers, sur les vrais réglages.
    public class PetRulesTests
    {
        static PetConfig Cfg => PetCatalog.Config;
        static PlaceholderLibrary Library => AssetDatabase.LoadAssetAtPath<PlaceholderLibrary>("Assets/_Game/Data/Config/PlaceholderLibrary.asset");
        static PetEntry Creature => Cfg.Find("");
        static PetEntry Robot => Cfg.Find("robot");

        [Test]
        public void Levels_CostMoreEachTime_AndStopAtTen()
        {
            Assert.AreEqual(1, PetRules.Level(Cfg, 0));
            Assert.AreEqual(1, PetRules.Level(Cfg, 99));
            Assert.AreEqual(2, PetRules.Level(Cfg, 100));
            Assert.AreEqual(2, PetRules.Level(Cfg, 299));
            Assert.AreEqual(3, PetRules.Level(Cfg, 300));
            Assert.AreEqual(10, PetRules.Level(Cfg, 4500));
            Assert.AreEqual((50, 200), PetRules.Step(Cfg, 150));
            Assert.AreEqual((0, 0), PetRules.Step(Cfg, 4500));
            var save = new SaveData();
            Assert.IsFalse(PetRules.AddXp(save, Cfg, "", 99));
            Assert.IsTrue(PetRules.AddXp(save, Cfg, "", 1));
            PetRules.AddXp(save, Cfg, "", 1000000);
            Assert.AreEqual(4500, PetRules.Of(save, "").xp);
            Assert.AreEqual(0, PetRules.Of(save, "robot").xp, "chacun son expérience");
        }

        [TestCase(1, 1f, 250f, 30f)] [TestCase(4, 1.15f, 280f, 30f)] [TestCase(5, 1.2f, 290f, 35f)] [TestCase(10, 1.45f, 340f, 40f)]
        public void Stats_FollowTheTable(int level, float bite, float health, float seconds)
        {
            Assert.AreEqual(bite, PetRules.BiteMult(Cfg, level), 1e-4f);
            Assert.AreEqual(health, PetRules.Health(Cfg, 250f, level), 1e-3f);
            Assert.AreEqual(seconds, PetRules.Seconds(Cfg, level));
        }

        [Test]
        public void Evolution_NeedsLevelMissionAndMoney()
        {
            var save = new SaveData { money = 1500 };
            PetRules.AddXp(save, Cfg, "", 1000); // niveau 5
            for (int i = 0; i < 49; i++) PetRules.CountKill(save, "", true);
            PetRules.CountKill(save, "", false);
            Assert.IsFalse(PetRules.CanEvolve(save, Cfg, Creature), "49 éliminations par lui");
            PetRules.CountKill(save, "", true);
            save.money = 1499; Assert.IsFalse(PetRules.Evolve(save, Cfg, Creature), "il manque 1 CR");
            save.money = 1600;
            Assert.IsTrue(PetRules.Evolve(save, Cfg, Creature));
            Assert.AreEqual((100, 2), (save.money, PetRules.Form(save, Creature)));
            Assert.IsTrue(PetRules.Has(save, Creature, PetPower.Lightning));
            Assert.IsFalse(PetRules.Has(save, Creature, PetPower.Howl));
            save.money = 99999;
            Assert.IsFalse(PetRules.Evolve(save, Cfg, Creature), "forme 3 : niveau 10 et 20 vagues");
            Assert.AreEqual(1, PetRules.Form(save, Robot));
        }

        [Test]
        public void RobotFinalForm_AsksForFiveBosses_AndKeepsBothPowers()
        {
            var save = new SaveData { money = 10000 };
            PetRules.AddXp(save, Cfg, "robot", 4500);
            for (int i = 0; i < 75; i++) PetRules.CountKill(save, "robot", false);
            Assert.IsTrue(PetRules.Evolve(save, Cfg, Robot));
            for (int i = 0; i < 4; i++) PetRules.CountBoss(save, "robot");
            Assert.IsFalse(PetRules.Evolve(save, Cfg, Robot));
            PetRules.CountBoss(save, "robot");
            Assert.IsTrue(PetRules.Evolve(save, Cfg, Robot));
            Assert.AreEqual(4500, save.money);
            Assert.IsNull(PetRules.Next(save, Robot));
            Assert.IsTrue(PetRules.Has(save, Robot, PetPower.Tracker) && PetRules.Has(save, Robot, PetPower.Guard));

            Assert.IsTrue(PetRules.SetLook(save, Robot, 1));
            Assert.AreEqual((1, 3), (PetRules.Look(save, Robot), PetRules.Form(save, Robot)), "l'ancien aspect garde la puissance");
            Assert.IsTrue(PetRules.SetLook(save, Robot, 3));
            Assert.AreEqual(3, PetRules.Look(save, Robot));
        }

        [Test]
        public void BothPets_AreFreeAndOwned_ByEveryone()
        {
            var save = SaveMigration.FromJson("{\"money\":500,\"selectedPet\":\"robot\"}"); // sauvegarde d'avant
            Assert.IsNotNull(save.pets);
            CollectionAssert.AreEqual(new[] { "", "robot" }, PetCatalog.Shown(Library).Select(p => p.id));
            foreach (var pet in PetCatalog.Shown(Library))
            {
                Assert.IsTrue(PetRules.Owns(save, pet));
                Assert.AreEqual(3, pet.forms.Length);
            }
            Assert.AreEqual("robot", PetCatalog.Selected(save, Library).id);
            Assert.AreEqual(500, save.money);
            Assert.IsNotNull(PetRules.Of(SaveMigration.FromJson("{\"pets\":null}"), ""));
        }

        [Test]
        public void PaidPet_IsDataOnly_AndHiddenWithoutAModel()
        {
            var cfg = ScriptableObject.CreateInstance<PetConfig>();
            var fox = new PetEntry { id = "renard-verre", displayName = "Renard de verre", price = 3000, forms = new[] { new PetForm { displayName = "Renard de verre", level = 1 } } };
            cfg.pets = new[] { Creature, fox };
            Assert.AreEqual(1, PetCatalog.Shown(Library, cfg).Count, "sans modèle : pas en vente");
            fox.model = Library.petModel;
            Assert.AreEqual(2, PetCatalog.Shown(Library, cfg).Count);

            var save = new SaveData { money = 2999 };
            Assert.IsFalse(PetRules.Buy(save, fox));
            Assert.IsFalse(PetRules.Select(save, fox), "pas possédé");
            save.money = 3000;
            Assert.IsTrue(PetRules.Buy(save, fox));
            Assert.IsFalse(PetRules.Buy(save, fox), "jamais payé deux fois");
            Assert.AreEqual(0, save.money);
            Assert.IsTrue(PetRules.Select(save, fox));
            Assert.IsTrue(PetRules.Owns(SaveMigration.FromJson(SaveMigration.ToJson(save)), fox));
            Assert.AreEqual("", PetCatalog.Selected(save, Library).id, "familier retiré du jeu : retour à la Créature, sans planter");
            Object.DestroyImmediate(cfg);
        }

        [Test]
        public void ProvisionalForms_UseTheSameModel_BiggerAndBrighter()
        {
            foreach (var pet in PetCatalog.Shown(Library))
            {
                var first = PetCatalog.Variant(Library, pet, 1);
                for (int form = 2; form <= 3; form++)
                {
                    var data = PetCatalog.FormOf(pet, form);
                    if (data.model != null) continue; // vrai modèle arrivé
                    Assert.AreSame(first.model, PetCatalog.Variant(Library, pet, form).model);
                    Assert.Greater(data.scale, PetCatalog.FormOf(pet, form - 1).scale);
                    Assert.Greater(data.glow, PetCatalog.FormOf(pet, form - 1).glow);
                }
            }
        }
    }
}
