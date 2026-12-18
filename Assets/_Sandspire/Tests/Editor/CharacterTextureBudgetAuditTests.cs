using System;
using NUnit.Framework;
using Sandspire.Editor;
using CharacterTextureMeasurement = Sandspire.Editor.CharacterTextureBudgetAudit.CharacterTextureMeasurement;

namespace Sandspire.Tests.Editor
{
    public sealed class CharacterTextureBudgetAuditTests
    {
        [Test]
        public void Character2048_ProducesNoFinding()
        {
            var report = CharacterTextureBudgetAudit.Audit(new[]
            {
                new CharacterTextureMeasurement("hero", true, 2048, 2048)
            });
            Assert.That(report.Count, Is.EqualTo(0));
        }

        [TestCase(4096, 2048)]
        [TestCase(2048, 4096)]
        [TestCase(4096, 4096)]
        [TestCase(5000, 1)]
        public void CharacterAtOrAbove4KOnEitherAxis_ReportsIdAndDimensions(int width, int height)
        {
            var report = CharacterTextureBudgetAudit.Audit(new[]
            {
                new CharacterTextureMeasurement("hero", true, width, height)
            });
            Assert.That(report.Count, Is.EqualTo(1));
            Assert.That(report[0].AssetId, Is.EqualTo("hero"));
            Assert.That(report[0].Width, Is.EqualTo(width));
            Assert.That(report[0].Height, Is.EqualTo(height));
        }

        [Test]
        public void MixedMeasurements_ExcludeNonCharactersAndPreserveFindingOrder()
        {
            var report = CharacterTextureBudgetAudit.Audit(new[]
            {
                new CharacterTextureMeasurement("first", true, 4096, 1),
                new CharacterTextureMeasurement("environment", false, 4096, 1),
                new CharacterTextureMeasurement("prop", false, 1, 4096),
                new CharacterTextureMeasurement("second", true, 1, 4096)
            });
            Assert.That(report.Count, Is.EqualTo(2));
            Assert.That(report[0].AssetId, Is.EqualTo("first"));
            Assert.That(report[1].AssetId, Is.EqualTo("second"));
        }

        [Test]
        public void MalformedMeasurements_ThrowArgumentException()
        {
            Assert.Throws<ArgumentNullException>(() => CharacterTextureBudgetAudit.Audit(null));
            Assert.Throws<ArgumentException>(() => CharacterTextureBudgetAudit.Audit(new[]
            {
                new CharacterTextureMeasurement(" ", true, 1, 1)
            }));
            Assert.Throws<ArgumentException>(() => CharacterTextureBudgetAudit.Audit(new[]
            {
                new CharacterTextureMeasurement("a", true, 0, 1)
            }));
            Assert.Throws<ArgumentException>(() => CharacterTextureBudgetAudit.Audit(new[]
            {
                new CharacterTextureMeasurement("a", false, 1, -1)
            }));
        }
    }
}
