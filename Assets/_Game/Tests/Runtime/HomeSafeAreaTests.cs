using NUnit.Framework;
using UnityEngine;

namespace Game.Runtime.Tests
{
    public class HomeSafeAreaTests
    {
        [Test]
        public void FullScreen_HasNoMargin() =>
            Assert.AreEqual(Vector4.zero, HomeController.SafeInsets(new Rect(0, 0, 1920, 1080), new Vector2(1920, 1080), new Vector2(1920, 1080)));

        [Test]
        public void Notch_IsConvertedToPanelUnits()
        {
            // Téléphone 2400x1080 physique affiché en 1200x540 : encoche à gauche (120 px), barre en bas (60 px).
            var insets = HomeController.SafeInsets(new Rect(120, 60, 2280, 1020), new Vector2(2400, 1080), new Vector2(1200, 540));
            Assert.AreEqual(new Vector4(60f, 0f, 0f, 30f), insets);
        }
    }
}
