using Game.Data;
using Game.Data.Rules;
using Game.Data.Save;
using NUnit.Framework;
using UnityEngine;

namespace Game.Data.Tests
{
    public class RunFeatsTests
    {
        static AchievementData A(string type, int t)
        {
            var a = ScriptableObject.CreateInstance<AchievementData>();
            a.conditionType = type; a.target = t;
            return a;
        }

        [Test]
        public void PerfectWave_ExtendsStreak_AndDamageBreaksIt()
        {
            var run = new RunStats(); var feats = new RunFeats();
            feats.WaveStarted(); Assert.IsTrue(feats.WaveCleared(ref run, 60f, 100f));
            feats.WaveStarted(); Assert.IsTrue(feats.WaveCleared(ref run, 60f, 100f));
            Assert.AreEqual(2, run.perfectWaveStreak);
            feats.WaveStarted(); feats.Hurt(5f);
            Assert.IsFalse(feats.WaveCleared(ref run, 60f, 95f));
            Assert.AreEqual(0, run.perfectWaveStreak);
        }

        [Test]
        public void SpeedAndNoReload_CountPerWave()
        {
            var run = new RunStats(); var feats = new RunFeats();
            feats.WaveStarted(); feats.WaveCleared(ref run, 14.9f, 100f);
            feats.WaveStarted(); feats.Reloaded(); feats.WaveCleared(ref run, 15f, 100f);
            Assert.AreEqual(1, run.speedClears);
            Assert.AreEqual(1, run.noReloadClears);
        }

        [Test]
        public void SilentClear_NeedsKillsWithoutAnyShot()
        {
            var run = new RunStats(); var feats = new RunFeats();
            feats.WaveStarted(); feats.WaveCleared(ref run, 60f, 100f);
            Assert.IsFalse(run.silentClear, "aucun kill");
            feats.WaveStarted(); feats.Shot(); feats.Killed(ref run, true, 1f); feats.WaveCleared(ref run, 60f, 100f);
            Assert.IsFalse(run.silentClear, "un tir");
            feats.WaveStarted(); feats.Killed(ref run, true, 1f); feats.WaveCleared(ref run, 60f, 100f);
            Assert.IsTrue(run.silentClear);
        }

        [Test]
        public void Clutch_OnlyLastEnemyBelow20Percent()
        {
            var run = new RunStats(); var feats = new RunFeats();
            feats.Killed(ref run, false, 0.1f);
            feats.Killed(ref run, true, 0.2f);
            Assert.AreEqual(0, run.clutches);
            feats.Killed(ref run, true, 0.19f);
            Assert.AreEqual(1, run.clutches);
        }

        [Test]
        public void Miracle_RequiresOneHealthPoint()
        {
            var run = new RunStats(); var feats = new RunFeats();
            feats.WaveCleared(ref run, 60f, 2f); Assert.IsFalse(run.miracle);
            feats.WaveCleared(ref run, 60f, 1f); Assert.IsTrue(run.miracle);
        }

        [Test]
        public void LifetimeDistanceAndPerfectWaves_ReadFromSave()
        {
            var save = new SaveData();
            save.lifetime.playtime = 99999; // l'ancien substitut ne doit plus débloquer Marathonien
            Assert.IsFalse(AchievementRules.IsUnlocked(A("lifetime_distance", 10000), new RunStats(), save));
            save.lifetime.distance = 10000; save.lifetime.perfectWaves = 5;
            Assert.IsTrue(AchievementRules.IsUnlocked(A("lifetime_distance", 10000), new RunStats(), save));
            Assert.IsTrue(AchievementRules.IsUnlocked(A("lifetime_perfect_waves", 5), new RunStats(), save));
        }
    }
}
