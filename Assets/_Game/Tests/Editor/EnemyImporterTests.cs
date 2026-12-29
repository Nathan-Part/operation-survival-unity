using Game.Data;
using Game.Data.Editor.Import;
using NUnit.Framework;
using UnityEditor;

namespace Game.Data.Tests
{
    public class EnemyImporterTests
    {
        const string WeaponsFixture = "Assets/_Game/Tests/Editor/Fixtures/weapons.test.json";
        const string EnemiesFixture = "Assets/_Game/Tests/Editor/Fixtures/enemies.test.json";
        const string WeaponsFolder = "Assets/_Game/Tests/Editor/Fixtures/Generated/Weapons";
        const string EnemiesFolder = "Assets/_Game/Tests/Editor/Fixtures/Generated/Enemies";
        const string UpgradeConfigPath = "Assets/_Game/Tests/Editor/Fixtures/Generated/UpgradeConfig.asset";
        const string CombatConfigPath = "Assets/_Game/Tests/Editor/Fixtures/Generated/EnemyCombatConfig.asset";

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset("Assets/_Game/Tests/Editor/Fixtures/Generated");
        }

        [Test]
        public void Import_CreatesEnemyDataAndResolvesWeaponRef()
        {
            WeaponImporter.Import(WeaponsFixture, WeaponsFolder, UpgradeConfigPath, new ImportReport());
            var report = new ImportReport();

            var result = EnemyImporter.Import(EnemiesFixture, EnemiesFolder, WeaponsFolder, CombatConfigPath, report);

            Assert.AreEqual(3, result.Enemies.Count);
            var tank = result.Enemies.Find(e => e.id == "tank");
            Assert.IsNotNull(tank.weapon);
            Assert.AreEqual("sniper", tank.weapon.id);
            Assert.AreEqual(ArmorType.Torso, tank.armor);
            Assert.AreEqual(2.6f, tank.hpMult, 0.0001f);

            Assert.AreEqual(60, result.CombatConfig.hitZones.headDamage);
            Assert.AreEqual(1.5f, result.CombatConfig.hitZones.headAboveY, 0.0001f);
        }

        [Test]
        public void Import_None_MeansBareHands_AndMissingDoesNot()
        {
            WeaponImporter.Import(WeaponsFixture, WeaponsFolder, UpgradeConfigPath, new ImportReport());
            string path = System.IO.Path.GetTempFileName();
            System.IO.File.WriteAllText(path, System.IO.File.ReadAllText(EnemiesFixture).Replace("\"weapon\": \"sniper\"", "\"weapon\": \"none\""));
            var result = EnemyImporter.Import(path, EnemiesFolder, WeaponsFolder, CombatConfigPath, new ImportReport());
            System.IO.File.Delete(path);

            var tank = result.Enemies.Find(e => e.id == "tank");
            Assert.IsTrue(tank.bareHands); Assert.IsNull(tank.weapon);
            Assert.IsFalse(result.Enemies.Find(e => e.id == "ghost").bareHands);
            Assert.IsFalse(result.Enemies.Find(e => e.id == "shooter").bareHands);
        }

        /// La vraie source redonne exactement les ennemis du jeu : un nouvel import n'efface ni les armes ni le Tank au corps à corps.
        [Test]
        public void RealSpec_MatchesTheGameData()
        {
            var expected = new System.Collections.Generic.Dictionary<string, string>
            {
                ["shooter"] = "default", ["sniper"] = "phantom_sr", ["boss"] = "lmg", ["commander"] = "hades", ["grenadier"] = "breacher", ["toxic"] = "shotgun",
                ["shielder"] = "jackal", ["medic"] = "pistol", ["stunner"] = "storm", ["cryo"] = "cyclone", ["ghost"] = "ember", ["rusher"] = "smg", ["bomber"] = "smg",
                ["tank"] = null, ["berserker"] = null, ["juggernaut"] = null
            };
            var result = EnemyImporter.Import("unity-spec/enemies.json", EnemiesFolder, "Assets/_Game/Data/Weapons", CombatConfigPath, new ImportReport());
            Assert.AreEqual(expected.Count, result.Enemies.Count);
            foreach (var fresh in result.Enemies)
            {
                var game = AssetDatabase.LoadAssetAtPath<EnemyData>($"Assets/_Game/Data/Enemies/{fresh.id}.asset");
                Assert.AreEqual(expected[fresh.id], game.weapon != null ? game.weapon.id : null, fresh.id);
                Assert.AreSame(game.weapon, fresh.weapon, fresh.id);
                Assert.AreEqual(expected[fresh.id] == null, game.bareHands, fresh.id);
                Assert.AreEqual(game.bareHands, fresh.bareHands, fresh.id);
                Assert.AreEqual(game.melee, fresh.melee, fresh.id);
                Assert.AreEqual(game.damageMult, fresh.damageMult, 0.0001f, fresh.id);
            }
            Assert.IsTrue(result.Enemies.Find(e => e.id == "tank").melee);
        }

        [Test]
        public void Import_DefaultsMissingMultipliersAndWarns()
        {
            WeaponImporter.Import(WeaponsFixture, WeaponsFolder, UpgradeConfigPath, new ImportReport());
            var report = new ImportReport();

            var result = EnemyImporter.Import(EnemiesFixture, EnemiesFolder, WeaponsFolder, CombatConfigPath, report);

            var ghost = result.Enemies.Find(e => e.id == "ghost");
            Assert.AreEqual(1.0f, ghost.hpMult, 0.0001f);
            Assert.AreEqual(1.0f, ghost.speedMult, 0.0001f);
            Assert.IsNull(ghost.weapon);
            Assert.IsTrue(report.Warnings.Exists(w => w.Contains("ghost")));
        }
    }
}
