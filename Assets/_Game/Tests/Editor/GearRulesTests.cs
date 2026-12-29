using System.Linq;
using Game.Data.Rules;
using Game.Data.Save;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Data.Tests
{
    public class GearRulesTests
    {
        static GearConfig Config => AssetDatabase.LoadAssetAtPath<GearConfig>("Assets/_Game/Resources/GearConfig.asset");
        static GameDatabase Db => AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");

        [Test]
        public void Total_AddsHeroItemsAndSet()
        {
            var config = ScriptableObject.CreateInstance<GearConfig>();
            config.heroes = new[] { new GearHero { id = "h", stats = new GearStats { resistance = 0.15f, jump = 0.25f } } };
            config.helmets = new[] { new GearItem { id = "m", stats = new GearStats { regen = 2f, reload = 0.1f } }, new GearItem { id = "m2" } };
            config.costumes = new[] { new GearItem { id = "c", stats = new GearStats { health = 10f, resistance = 0.1f } } };
            config.sets = new[] { new GearSet { helmet = "m", costume = "c", stats = new GearStats { health = 5f, resistance = 0.5f } } };

            var mixed = GearRules.Total(config, "h", "m2", "c");
            Assert.AreEqual(10f, mixed.health);
            Assert.AreEqual(0.25f, mixed.resistance, 1e-5f);
            Assert.AreEqual(0.25f, mixed.jump, 1e-5f);
            var full = GearRules.Total(config, "h", "m", "c");
            Assert.AreEqual(15f, full.health);
            Assert.AreEqual(2f, full.regen);
            Assert.AreEqual(config.maxResistance, full.resistance, 1e-5f, "plafond");
            Assert.AreEqual(0f, config.heroes[0].stats.health, "les réglages ne sont pas modifiés");
            Assert.AreEqual(0f, GearRules.Total(null, "h", "m", "c").health);
            Assert.AreEqual(0f, GearRules.Total(config, "?", null, "cost:none").health);
        }

        [Test]
        public void Lines_ShowRealEffects() =>
            CollectionAssert.AreEqual(new[] { "+20 vie", "-4 % vitesse", "+5 % résistance" },
                GearRules.Lines(new GearStats { health = 20f, speed = -0.04f, resistance = 0.05f }));

        [Test]
        public void Data_MatchesTheSettingsFile()
        {
            var config = Config;
            CollectionAssert.AreEqual(new[] { "perso:blue-soldier", "perso:robot", "perso:titane", "perso:croa" }, Db.characters.Select(c => c.id));
            CollectionAssert.AreEqual(config.heroes.Select(h => h.id), Db.characters.Select(c => c.id));
            foreach (var hero in config.heroes)
            {
                var data = Db.characters.First(c => c.id == hero.id);
                Assert.AreEqual((hero.displayName, hero.price, hero.rarity, hero.health, hero.regen, hero.speed),
                    (data.displayName, data.price, data.rarity, data.baseHealth, data.baseRegen, data.baseSpeed), hero.id);
                Assert.IsTrue(data.modelPrefab != null && data.headModel != null, hero.id + " : modèles");
            }
            foreach (var (items, type) in new[] { (config.helmets, AccessoryType.Helmet), (config.costumes, AccessoryType.Costume) })
                foreach (var item in items)
                {
                    var data = Db.accessories.Single(a => a.id == item.id);
                    Assert.AreEqual((item.displayName, item.price, item.rarity, item.coversHead, type),
                        (data.displayName, data.price, data.rarity, data.coversHead, data.accessoryType), item.id);
                    Assert.IsTrue(data.modelPrefab != null && data.image != null, item.id + " : modèle et vignette");
                    Assert.IsNotEmpty(GearRules.Lines(item.stats), item.id + " : aucun effet");
                }
            foreach (var set in config.sets)
            {
                Assert.IsTrue(config.helmets.Any(i => i.id == set.helmet) && config.costumes.Any(i => i.id == set.costume), set.displayName);
                Assert.IsNotEmpty(GearRules.Lines(set.stats), set.displayName);
            }
            Assert.IsTrue(Db.accessories.Any(a => a.id == "helm:none") && Db.accessories.Any(a => a.id == "cost:none"));
        }

        /// La meilleure combinaison aide, sans rendre invincible.
        [Test]
        public void EveryCombination_StaysModest()
        {
            var config = Config;
            foreach (var hero in config.heroes)
                foreach (var helmet in config.helmets)
                    foreach (var costume in config.costumes)
                    {
                        var total = GearRules.Total(config, hero.id, helmet.id, costume.id);
                        string label = $"{hero.id} {helmet.id} {costume.id}";
                        Assert.LessOrEqual(total.health, 30f, label);
                        Assert.LessOrEqual(total.regen, 6f, label);
                        Assert.LessOrEqual(total.speed, 0.12f, label);
                        Assert.LessOrEqual(total.resistance, config.maxResistance, label);
                    }
        }

        [Test]
        public void OldSave_SentinelBecomesAnOutfit()
        {
            var save = SaveMigration.FromJson("{\"ownedCharacters\":[\"perso:blue-soldier\",\"perso:guard\"],\"selectedCharacterId\":\"perso:guard\"," +
                "\"ownedPaints\":{\"perso:guard\":[\"red\",\"blue\"]},\"selectedPaints\":{\"perso:guard\":\"red\"},\"money\":70}");
            CollectionAssert.AreEqual(new[] { "perso:blue-soldier" }, save.ownedCharacters);
            Assert.AreEqual("perso:blue-soldier", save.selectedCharacterId);
            CollectionAssert.IsSubsetOf(new[] { "helm:none", "cost:none", "helm:sentinel", "cost:sentinel" }, save.ownedAccessories);
            Assert.AreEqual("helm:sentinel", save.equipped["helmet"]);
            Assert.AreEqual("cost:sentinel", save.equipped["costume"]);
            Assert.AreEqual("red", ShopRules.PaintOf(save, "helm:sentinel"));
            Assert.AreEqual("red", ShopRules.PaintOf(save, "cost:sentinel"));
            Assert.IsFalse(save.ownedPaints.ContainsKey("perso:guard"));
            Assert.AreEqual(70, save.money);

            // Relue, elle ne bouge plus : la tenue retirée ne revient pas toute seule.
            save.equipped["helmet"] = "helm:none";
            var again = SaveMigration.FromJson(SaveMigration.ToJson(save));
            Assert.AreEqual("helm:none", again.equipped["helmet"]);
            Assert.AreEqual(1, again.ownedAccessories.Count(a => a == "cost:sentinel"));
            Assert.AreEqual("red", ShopRules.PaintOf(again, "cost:sentinel"));
        }

        [Test]
        public void OldSave_SentinelNotSelected_KeepsWhatIsWorn()
        {
            var save = SaveMigration.FromJson("{\"ownedCharacters\":[\"perso:guard\",\"perso:robot\"],\"selectedCharacterId\":\"perso:robot\"," +
                "\"equipped\":{\"helmet\":\"helm:insect\",\"costume\":\"cost:none\"}}");
            CollectionAssert.AreEquivalent(new[] { "perso:blue-soldier", "perso:robot" }, save.ownedCharacters);
            Assert.AreEqual("perso:robot", save.selectedCharacterId);
            Assert.AreEqual("helm:insect", save.equipped["helmet"]);
            Assert.AreEqual("cost:none", save.equipped["costume"]);
            CollectionAssert.Contains(save.ownedAccessories, "cost:sentinel");
        }

        [Test]
        public void SaveWithoutSentinel_GetsNothing()
        {
            var save = SaveMigration.FromJson("{\"money\":10}");
            CollectionAssert.DoesNotContain(save.ownedAccessories, "helm:sentinel");
            Assert.AreEqual("helm:none", save.equipped["helmet"]);
        }
    }
}
