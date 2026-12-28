using NUnit.Framework;
using UnityEngine;

namespace Game.Runtime.Tests
{
    public class PowerUpEffectsTests
    {
        GameObject go;
        PowerUpRuntime power;

        [SetUp] public void SetUp() { go = new GameObject("p"); power = go.AddComponent<PowerUpRuntime>(); }
        [TearDown] public void TearDown() => Object.DestroyImmediate(go);

        [Test]
        public void Slowmo_RunsEnemiesAt40Percent()
        {
            Assert.AreEqual(1f, power.EnemyTimeScale);
            power.Activate("slowmo", 8f, false);
            Assert.AreEqual(0.4f, power.EnemyTimeScale);
        }

        [Test]
        public void TimedMultipliers_MatchWeb()
        {
            foreach (var id in new[] { "berserk", "xp_boost", "radar_boost", "loot_master", "extended_mag", "full_auto", "piercing_rounds", "explosive_ammo" })
                power.Activate(id, 8f, false);
            Assert.AreEqual(2f, power.MeleeMult);
            Assert.AreEqual(2f, power.XpMult);
            Assert.AreEqual(2f, power.RadarRangeMult);
            Assert.AreEqual(2f, power.DropMult);
            Assert.AreEqual(2, power.MagMult);
            Assert.IsTrue(power.FullAuto && power.Piercing && power.Explosive);
        }

        [Test]
        public void MagazineResize_FillsWhenGrowing_ClampsWhenShrinking()
        {
            var ammo = new AmmoModel(10, 1f);
            ammo.TryConsume();
            ammo.Resize(20); Assert.AreEqual(20, ammo.InMag);
            ammo.Resize(10); Assert.AreEqual(10, ammo.InMag);
            Assert.AreEqual(10, ammo.MagSize);
        }

        [Test]
        public void MoveSpread_GrowsWithSpeed_CancelledByAimOrSteady()
        {
            Assert.AreEqual(1f, CombatModifiers.MoveSpread(false, false, false, false));
            Assert.AreEqual(1.5f, CombatModifiers.MoveSpread(false, true, false, false));
            Assert.AreEqual(2.5f, CombatModifiers.MoveSpread(false, true, true, false));
            Assert.AreEqual(1f, CombatModifiers.MoveSpread(true, true, true, false));
            Assert.AreEqual(1f, CombatModifiers.MoveSpread(false, true, true, true));
            Assert.AreEqual(0f, CombatModifiers.SpreadRadius(1f));
        }

        [Test]
        public void Ricochet_OnlyTowardsEnemiesInReflectedCone()
        {
            Assert.IsTrue(CombatModifiers.InRicochetCone(Vector3.zero, Vector3.forward, new Vector3(1f, 0f, 8f)));
            Assert.IsFalse(CombatModifiers.InRicochetCone(Vector3.zero, Vector3.forward, new Vector3(8f, 0f, 1f)));
            Assert.IsFalse(CombatModifiers.InRicochetCone(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, 16f)));
        }

        [Test]
        public void Barrels_ChainOnlyWithinRadius()
        {
            int chained = 0;
            System.Action count = () => chained++;
            ExplosiveBarrel.Chained += count;
            var first = ExplosiveBarrel.Spawn(Vector3.zero, null);
            ExplosiveBarrel.Spawn(new Vector3(2f, 0f, 0f), null);
            ExplosiveBarrel.Spawn(new Vector3(5f, 0f, 0f), null); // atteint par le 2e, pas par le 1er
            var far = ExplosiveBarrel.Spawn(new Vector3(30f, 0f, 0f), null);
            try
            {
                first.Explode();
                Assert.AreEqual(2, chained);
                Assert.IsTrue(far != null);
            }
            finally { ExplosiveBarrel.Chained -= count; if (far != null) Object.DestroyImmediate(far.gameObject); }
        }
    }
}
