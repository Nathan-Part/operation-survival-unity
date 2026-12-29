using Game.Data;
using NUnit.Framework;
using UnityEngine;

namespace Game.Runtime.Tests
{
    public class LobbyBackdropTests
    {
        [TestCase("utopia", "utopia")]
        [TestCase("orion", "orion")]
        [TestCase("urban", "urban")]
        [TestCase("inconnue", "utopia")]
        [TestCase(null, "utopia")]
        public void Find_GivesTheMapBackdrop_OrUtopia(string mapId, string expected)
        {
            var library = ScriptableObject.CreateInstance<LobbyBackdropLibrary>();
            try { Assert.AreEqual(expected, library.Find(mapId).mapId); }
            finally { Object.DestroyImmediate(library); }
        }

        [TestCase(16f / 9f)]
        [TestCase(20f / 9f)]
        [TestCase(4f / 3f)]
        public void CropScale_KeepsThePreviousImageInPlace(float view)
        {
            Assert.AreEqual(Vector2.one, LobbyBackdrop.CropScale(1.76f, 1.76f, view));
            var scale = LobbyBackdrop.CropScale(1.5f, 2f, view);
            Vector2 before = LobbyBackgroundFitter.CoverSize(1f, view, 1.5f), after = LobbyBackgroundFitter.CoverSize(1f, view, 2f);
            Assert.AreEqual(after.x, scale.x * before.x, 1e-4f);
            Assert.AreEqual(after.y, scale.y * before.y, 1e-4f);
        }
    }
}
