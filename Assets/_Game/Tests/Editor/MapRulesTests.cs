using Game.Data.Rules;
using NUnit.Framework;

namespace Game.Data.Tests
{
    public class MapRulesTests
    {
        [Test]
        public void SceneNameFor_Utopia_ReturnsUtopiaScene()
        {
            Assert.AreEqual("Utopia", MapRules.SceneNameFor("utopia"));
        }

        [Test]
        public void SceneNameFor_Urban_ReturnsUrbanScene()
        {
            Assert.AreEqual("Urban", MapRules.SceneNameFor("urban"));
        }

        [Test]
        public void SceneNameFor_Orion_ReturnsOrionScene()
        {
            Assert.AreEqual("Orion", MapRules.SceneNameFor("orion"));
        }

        [Test]
        public void SceneNameFor_UnavailableOrUnknownMaps_FallBackToUtopia()
        {
            Assert.AreEqual("Utopia", MapRules.SceneNameFor("portal"));
            Assert.AreEqual("Utopia", MapRules.SceneNameFor(null));
            Assert.AreEqual("Utopia", MapRules.SceneNameFor("inconnu"));
        }

        [Test]
        public void IsAvailable_TrueForDeliveredMaps()
        {
            Assert.IsTrue(MapRules.IsAvailable("utopia"));
            Assert.IsTrue(MapRules.IsAvailable("urban"));
            Assert.IsTrue(MapRules.IsAvailable("orion"));
            Assert.IsFalse(MapRules.IsAvailable("portal"));
            Assert.IsFalse(MapRules.IsAvailable(null));
            Assert.IsFalse(MapRules.IsAvailable("inconnu"));
        }
    }
}
