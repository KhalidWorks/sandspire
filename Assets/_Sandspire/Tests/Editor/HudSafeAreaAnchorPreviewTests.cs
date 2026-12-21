using System.Globalization;
using NUnit.Framework;
using Sandspire.Editor;
using UnityEngine;

namespace Sandspire.Tests.Editor
{
    public sealed class HudSafeAreaAnchorPreviewTests
    {
        [Test]
        public void InsetRectangle_UsesSuppliedOriginAndDimensions()
        {
            var result = HudSafeAreaAnchorPreview.Map(new Rect(30, 50, 400, 600), new Vector2(0.25f, 0.75f));
            Assert.That(result, Is.EqualTo(new Vector2(130, 500)));
        }

        [TestCase(0, 0, 30, 50)]
        [TestCase(1, 0, 430, 50)]
        [TestCase(0, 1, 30, 650)]
        [TestCase(1, 1, 430, 650)]
        public void Corners_MapToBottomOriginRectangleEdges(float x, float y, float expectedX, float expectedY)
        {
            var result = HudSafeAreaAnchorPreview.Map(new Rect(30, 50, 400, 600), new Vector2(x, y));
            Assert.That(result, Is.EqualTo(new Vector2(expectedX, expectedY)));
        }

        [Test]
        public void Midpoint_MapsToSafeRectangleCenter()
        {
            var result = HudSafeAreaAnchorPreview.Map(new Rect(30, 50, 400, 600), new Vector2(0.5f, 0.5f));
            Assert.That(result, Is.EqualTo(new Vector2(230, 350)));
        }

        [Test]
        public void ArabicAndEnglish_PreserveScreenSidePlacement()
        {
            var originalCulture = CultureInfo.CurrentCulture;
            try
            {
                var safeArea = new Rect(30, 50, 400, 600);
                var left = new Vector2(0.25f, 0.75f);
                var right = new Vector2(0.75f, 0.25f);
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-SA");
                var arabicLeft = HudSafeAreaAnchorPreview.Map(safeArea, left);
                var arabicRight = HudSafeAreaAnchorPreview.Map(safeArea, right);
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
                var englishLeft = HudSafeAreaAnchorPreview.Map(safeArea, left);
                var englishRight = HudSafeAreaAnchorPreview.Map(safeArea, right);
                Assert.That(arabicLeft, Is.EqualTo(new Vector2(130, 500)));
                Assert.That(arabicRight, Is.EqualTo(new Vector2(330, 200)));
                Assert.That(englishLeft, Is.EqualTo(arabicLeft));
                Assert.That(englishRight, Is.EqualTo(arabicRight));
                Assert.That(arabicLeft.x < 230, Is.EqualTo(true));
                Assert.That(arabicRight.x > 230, Is.EqualTo(true));
            }
            finally
            {
                CultureInfo.CurrentCulture = originalCulture;
            }
        }
    }
}
