using NUnit.Framework;
using UnityEngine;

namespace Game.Runtime.Tests
{
    public class LobbyFramingTests
    {
        [TestCase(1.8f, 0.47f, 40f)]
        [TestCase(1.6f, 0.52f, 60f)]
        public void Distance_MakesTheCharacterFillTheRequestedFraction(float height, float fraction, float fov)
        {
            float distance = LobbyCharacterStage.DistanceForFraction(height, fraction, fov);
            float visibleHeight = 2f * distance * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            Assert.AreEqual(fraction, height / visibleHeight, 1e-4f);
        }
    }
}
