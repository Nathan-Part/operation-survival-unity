using NUnit.Framework;
using UnityEngine;

namespace Game.Runtime.Tests
{
    public class TwoBoneIkTests
    {
        [Test]
        public void Elbow_KeepsBoneLengthsAndBendsTowardHint()
        {
            var target = new Vector3(0f, 0f, 0.4f);
            var elbow = TwoBoneIk.Elbow(Vector3.zero, target, Vector3.down, 0.3f, 0.28f, out var reached);
            Assert.AreEqual(0.3f, elbow.magnitude, 1e-4f);
            Assert.AreEqual(0.28f, Vector3.Distance(elbow, reached), 1e-4f);
            Assert.AreEqual(0f, Vector3.Distance(target, reached), 1e-4f);
            Assert.Less(elbow.y, -0.05f);
        }

        [Test]
        public void Elbow_TargetOutOfReach_StretchesTowardIt()
        {
            TwoBoneIk.Elbow(Vector3.zero, new Vector3(0f, 0f, 5f), Vector3.down, 0.3f, 0.3f, out var reached);
            Assert.AreEqual(0.597f, reached.z, 1e-3f);
        }

        [Test]
        public void Solve_PutsHandOnTarget()
        {
            var a = new GameObject("arm").transform; var b = new GameObject("fore").transform; var c = new GameObject("hand").transform;
            try
            {
                b.SetParent(a); c.SetParent(b);
                b.position = new Vector3(0f, -0.3f, 0f); c.position = new Vector3(0f, -0.58f, 0f);
                var target = new Vector3(0.1f, -0.1f, 0.35f);
                TwoBoneIk.Solve(a, b, c, target, Vector3.down, 1f);
                Assert.AreEqual(0f, Vector3.Distance(c.position, target), 1e-3f);
            }
            finally { Object.DestroyImmediate(a.gameObject); }
        }
    }
}
