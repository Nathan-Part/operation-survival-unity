using Game.Data;
using NUnit.Framework;

namespace Game.Runtime.Tests
{
    public class EnemyLocoMapTests
    {
        const float Run = 4f;

        [TestCase(EnemyState.Idle, 1.8f, false, AnimRole.Walk)]    // patrouille : il marche, il ne glisse plus
        [TestCase(EnemyState.Idle, 0f, false, AnimRole.Idle)]
        [TestCase(EnemyState.Chase, 4f, false, AnimRole.Run)]
        [TestCase(EnemyState.Chase, 0f, false, AnimRole.Idle)]     // bloqué : il ne court pas sur place
        [TestCase(EnemyState.Attack, 0f, false, AnimRole.Idle)]    // tireur : debout, pas de coup de poing
        [TestCase(EnemyState.Attack, 0f, true, AnimRole.Attack)]
        [TestCase(EnemyState.Dead, 0f, true, AnimRole.Dead)]
        public void RoleFollowsStateAndRealSpeed(EnemyState state, float speed, bool melee, AnimRole expected) =>
            Assert.AreEqual(expected, EnemyLocoMap.RoleFor(state, speed, Run, melee));

        [Test]
        public void SuppressedEnemy_StandsStill() =>
            Assert.AreEqual(AnimRole.Idle, EnemyLocoMap.RoleFor(EnemyState.Chase, 3f, Run, true, suppressed: true));

        [Test]
        public void LegRate_FollowsSpeedWithinBounds()
        {
            Assert.AreEqual(1f, EnemyLocoMap.LegRate(4f, 4f), 1e-4f);
            Assert.AreEqual(0.6f, EnemyLocoMap.LegRate(0.1f, 4f), 1e-4f);
            Assert.AreEqual(1.7f, EnemyLocoMap.LegRate(20f, 4f), 1e-4f);
        }
    }
}
