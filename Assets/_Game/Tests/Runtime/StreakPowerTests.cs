using System.IO;
using Game.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Runtime.Tests
{
    /// Puissance validée des séries de points : chiffres dans les données, dégâts qui suivent la vague, Boss à moitié.
    public class StreakPowerTests
    {
        static EconomyConfig Economy => AssetDatabase.LoadAssetAtPath<EconomyConfig>("Assets/_Game/Data/Config/EconomyConfig.asset");
        static GameDatabase Db => AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Game/Data/GameDatabase.asset");
        GameObject go;

        [TearDown] public void Clean() { if (go != null) Object.DestroyImmediate(go); }

        EnemyHealth Enemy(string id, int wave)
        {
            if (go != null) Object.DestroyImmediate(go);
            go = new GameObject(id);
            var health = go.AddComponent<EnemyHealth>();
            health.Init(System.Array.Find(Db.enemies, e => e != null && e.id == id), wave, 1f, Db.enemyCombatConfig.hitZones);
            return health;
        }

        [Test]
        public void Data_HoldsTheValidatedNumbers()
        {
            var cost = Economy.loadoutThresholds; var p = Economy.streakPower;
            Assert.AreEqual(new[] { 600, 900, 800, 1200, 1800, 1500, 2000 }, new[] { cost.mine, cost.dog, cost.carepackage, cost.turret, cost.airstrike, cost.raptor, cost.exosuit });
            Assert.AreEqual(0.5f, p.bossMult);
            Assert.AreEqual((0.15f, 15, 25f), (p.turretShare, p.turretMin, p.turretSeconds));
            Assert.AreEqual((3f, 300, 5f), (p.mineShare, p.mineMin, p.mineRadius));
            Assert.AreEqual((4f, 400, 8f), (p.strikeShare, p.strikeMin, p.strikeRadius));
            Assert.AreEqual((0.3f, 30, 250f), (p.petShare, p.petMin, p.petHealth));
            Assert.AreEqual((250, 3, 50f, 2), (p.crateMoney, p.crateGrenades, p.crateHeal, p.crateMedkits));
            Assert.AreEqual((0.4f, 2), (p.raptorShare, p.raptorTargets));
            Assert.AreEqual((0.35f, 75, 1f, 140, 500f), (p.cannonShare, p.cannonMin, p.punchShare, p.punchMin, p.robotArmour));
        }

        [Test]
        public void ReimportingTheSpec_KeepsTheCrateCost() =>
            StringAssert.Contains($"\"carepackage\": {Economy.loadoutThresholds.carepackage}", File.ReadAllText("unity-spec/economy.json"));

        [TestCase(1, 15, 300, 400, 30, 75, 140)]
        [TestCase(5, 30, 582, 776, 59, 75, 194)]
        [TestCase(10, 67, 1332, 1776, 134, 156, 444)]
        [TestCase(20, 349, 6963, 9284, 697, 813, 2321)]
        public void Damage_FollowsTheWave_WithAFloor(int wave, int turret, int mine, int strike, int pet, int cannon, int punch)
        {
            var e = Enemy("shooter", wave); var p = Economy.streakPower;
            Assert.AreEqual(turret, StreakRules.Damage(e, p.turretShare, p.turretMin));
            Assert.AreEqual(mine, StreakRules.Damage(e, p.mineShare, p.mineMin));
            Assert.AreEqual(strike, StreakRules.Damage(e, p.strikeShare, p.strikeMin));
            Assert.AreEqual(pet, StreakRules.Damage(e, p.petShare, p.petMin));
            Assert.AreEqual(cannon, StreakRules.Damage(e, p.cannonShare, p.cannonMin));
            Assert.AreEqual(punch, StreakRules.Damage(e, p.punchShare, p.punchMin));
        }

        [TestCase(5)] [TestCase(10)] [TestCase(20)]
        public void Boss_TakesHalf_AndATankNoMoreThanAnOrdinaryEnemy(int wave)
        {
            int ordinary = StreakRules.Damage(Enemy("shooter", wave), 1f);
            Assert.AreEqual(ordinary, StreakRules.Damage(Enemy("tank", wave), 1f), 1);
            var boss = Enemy("boss", wave);
            Assert.AreEqual(ordinary * 0.5f, StreakRules.Damage(boss, 1f), 1);
            Assert.AreEqual(40, Mathf.Ceil((float)boss.MaxHealth / StreakRules.Damage(boss, Economy.streakPower.raptorShare)), 1, "morsures de raptor pour le Boss");
        }
    }
}
