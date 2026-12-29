using NUnit.Framework;
using UnityEngine;

namespace Game.Runtime.Tests
{
    public class ImpactRulesTests
    {
        static Vector3 Hit(float speed, float offset = 0f, float weight = 1f, bool survivor = false) => ImpactRules.Launch(Vector3.forward, speed, offset, weight, survivor);

        [Test]
        public void Faster_ThrowsFartherAndHigher_InTheCarDirection()
        {
            var slow = Hit(8f); var fast = Hit(18f);
            Assert.Greater(slow.z, 0f);
            Assert.Greater(fast.z, slow.z);
            Assert.Greater(fast.y, slow.y);
            Assert.AreEqual(0f, fast.x, 0.001f, "de face : tout droit");
            Assert.Less(ImpactRules.Launch(Vector3.back, -6f, 0f, 1f, false).z, 0f, "marche arrière : vers l'arrière");
        }

        [Test]
        public void OffCentre_PushesToThatSide()
        {
            Assert.Greater(Hit(12f, 0.8f).x, 1f);
            Assert.Less(Hit(12f, -0.8f).x, -1f);
            Assert.Greater(Mathf.Abs(Hit(8f, 0f, 1f, true).x), 2.5f, "un survivant quitte toujours le passage");
        }

        [Test]
        public void BelowRamSpeed_NoThrow_NoNoise()
        {
            Assert.AreEqual(Vector3.zero, Hit(4.9f, 0.5f, 1f, true));
            Assert.AreEqual(0f, ImpactRules.Force(4.9f, 7f));
        }

        [TestCase(0.9f, false), TestCase(1f, false), TestCase(1.1f, false), TestCase(1.34f, true), TestCase(1.5f, true), TestCase(1.9f, true)]
        public void Weight_ComesFromTheScale(float scale, bool heavy) => Assert.AreEqual(heavy, ImpactRules.IsHeavy(ImpactRules.Weight(scale)));

        [Test]
        public void Heavies_BarelyMove_AndCostMoreSpeed()
        {
            float previousThrow = Hit(15f).magnitude, previousLoss = ImpactRules.SpeedLost(1f);
            Assert.AreEqual(0.12f, previousLoss, 0.001f);
            foreach (float scale in new[] { 1.34f, 1.5f, 1.9f })
            {
                float weight = ImpactRules.Weight(scale);
                var push = Hit(15f, 0f, weight);
                Assert.AreEqual(0f, push.y, "un lourd ne décolle pas");
                Assert.Less(push.magnitude, previousThrow);
                Assert.Greater(ImpactRules.SpeedLost(weight), previousLoss);
                Assert.Greater(ImpactRules.PushSpeed(weight), 1f, "la voiture avance toujours");
                previousThrow = push.magnitude; previousLoss = ImpactRules.SpeedLost(weight);
            }
            Assert.LessOrEqual(previousLoss, 0.75f);
        }

        [Test]
        public void Shake_IsShort_Bounded_AndNeverAddsUp()
        {
            var shake = new ImpactShake();
            for (int i = 0; i < 10; i++) shake.Hit(1f, i * 0.02f);
            float worst = 0f;
            for (float t = 0f; t < 1f; t += 0.01f) worst = Mathf.Max(worst, Mathf.Abs(shake.Sample(t)));
            Assert.Greater(worst, 0.5f);
            Assert.LessOrEqual(worst, ImpactShake.MaxDegrees);
            Assert.AreEqual(0f, shake.Sample(ImpactShake.Seconds + 0.01f));
        }
    }
}
