using System.Linq;
using Game.Data.Rules;
using Game.Data.Save;
using NUnit.Framework;
using UnityEngine;

namespace Game.Data.Tests
{
    /// Couleur principale d'un personnage ou d'une arme : achat, possession, retour à l'origine, sauvegardes.
    public class PaintRulesTests
    {
        const string Robot = "perso:robot", Raptor = "raptor";

        static SaveData Rich() => new SaveData
        {
            money = 1000,
            ownedWeapons = new System.Collections.Generic.List<string> { "default", Raptor },
            ownedCharacters = new System.Collections.Generic.List<string> { "perso:blue-soldier", Robot },
        };

        [Test]
        public void Original_IsFreeAndSelectedByDefault()
        {
            var save = Rich();
            Assert.AreEqual("", ShopRules.PaintOf(save, Raptor));
            Assert.IsTrue(ShopRules.OwnsPaint(save, Raptor, ""));
        }

        [Test]
        public void Buy_DebitsOnce_ForThisModelOnly()
        {
            var save = Rich();
            Assert.IsTrue(ShopRules.BuyPaint(save, Raptor, "red", 150));
            Assert.AreEqual(850, save.money);
            Assert.IsTrue(ShopRules.OwnsPaint(save, Raptor, "red"));
            Assert.IsFalse(ShopRules.OwnsPaint(save, "default", "red"));
            Assert.IsFalse(ShopRules.OwnsPaint(save, Robot, "red"));
            Assert.IsFalse(ShopRules.BuyPaint(save, Raptor, "red", 150), "déjà achetée");
            Assert.AreEqual(850, save.money);
        }

        [Test]
        public void Buy_RefusedWithoutMoneyOrModel()
        {
            var save = Rich();
            save.money = 149;
            Assert.IsFalse(ShopRules.BuyPaint(save, Raptor, "red", 150));
            save.money = 1000;
            Assert.IsFalse(ShopRules.BuyPaint(save, "hades", "red", 150), "arme non possédée");
            Assert.IsFalse(ShopRules.BuyPaint(save, "perso:guard", "red", 250), "personnage non possédé");
            Assert.IsFalse(ShopRules.BuyPaint(save, Raptor, "", 150), "l'origine ne s'achète pas");
            Assert.AreEqual(1000, save.money);
        }

        [Test]
        public void Equip_NeedsThePaint_AndOriginalIsAlwaysAvailable()
        {
            var save = Rich();
            Assert.IsFalse(ShopRules.EquipPaint(save, Robot, "blue"));
            ShopRules.BuyPaint(save, Robot, "blue", 250);
            Assert.AreEqual("", ShopRules.PaintOf(save, Robot), "acheter n'équipe pas, comme le reste de la boutique");
            Assert.IsTrue(ShopRules.EquipPaint(save, Robot, "blue"));
            Assert.AreEqual("blue", ShopRules.PaintOf(save, Robot));
            Assert.IsTrue(ShopRules.EquipPaint(save, Robot, ""));
            Assert.AreEqual("", ShopRules.PaintOf(save, Robot));
            Assert.IsTrue(ShopRules.OwnsPaint(save, Robot, "blue"), "la couleur reste achetée");
            Assert.IsFalse(ShopRules.EquipPaint(save, "hades", ""), "modèle non possédé");
        }

        [Test]
        public void OldSave_LoadsWithoutLosingAnything()
        {
            var save = SaveMigration.FromJson("{\"v\":1,\"money\":420,\"xp\":77,\"ownedWeapons\":[\"default\",\"raptor\"],\"selectedWeapon\":\"raptor\"}");
            Assert.AreEqual(420, save.money);
            Assert.AreEqual(77, save.xp);
            Assert.AreEqual(Raptor, save.selectedWeapon);
            CollectionAssert.Contains(save.ownedWeapons, Raptor);
            Assert.AreEqual("", ShopRules.PaintOf(save, Raptor));
            Assert.IsTrue(ShopRules.BuyPaint(save, Raptor, "red", 150));
        }

        [Test]
        public void NewSave_RoundTrips()
        {
            var save = Rich();
            ShopRules.BuyPaint(save, Raptor, "red", 150);
            ShopRules.BuyPaint(save, Raptor, "black", 150);
            ShopRules.BuyPaint(save, Robot, "pink", 250);
            ShopRules.EquipPaint(save, Raptor, "black");
            var back = SaveMigration.FromJson(SaveMigration.ToJson(save));
            Assert.AreEqual(450, back.money);
            Assert.AreEqual("black", ShopRules.PaintOf(back, Raptor));
            CollectionAssert.AreEquivalent(new[] { "red", "black" }, back.ownedPaints[Raptor]);
            Assert.AreEqual("", ShopRules.PaintOf(back, Robot));
            Assert.IsTrue(ShopRules.OwnsPaint(back, Robot, "pink"));
        }

        [Test]
        public void DamagedPaintFields_FallBackToOriginal()
        {
            var save = SaveMigration.FromJson("{\"money\":5,\"ownedPaints\":null,\"selectedPaints\":null}");
            Assert.AreEqual(5, save.money);
            Assert.AreEqual("", ShopRules.PaintOf(save, "default"));
            save = SaveMigration.FromJson("{\"ownedPaints\":{\"default\":null},\"selectedPaints\":{\"default\":\"red\"}}");
            Assert.AreEqual("", ShopRules.PaintOf(save, "default"), "couleur choisie mais jamais achetée");
        }

        [Test]
        public void Palette_HasTenDistinctPaintsWithPrices()
        {
            var config = ScriptableObject.CreateInstance<EconomyConfig>();
            Assert.AreEqual(10, config.paints.Length);
            Assert.AreEqual(10, config.paints.Select(p => p.id).Distinct().Count());
            foreach (var p in config.paints) Assert.IsTrue(ColorUtility.TryParseHtmlString(p.colorHex, out _), p.id);
            Assert.Greater(config.characterPaintPrice, 0);
            Assert.Greater(config.weaponPaintPrice, 0);
            Assert.AreEqual(config.paints[3].colorHex, config.PaintHex(config.paints[3].id));
            Assert.IsNull(config.PaintHex(""));
            Assert.IsNull(config.PaintHex("inconnue"));
            Object.DestroyImmediate(config);
        }
    }
}
