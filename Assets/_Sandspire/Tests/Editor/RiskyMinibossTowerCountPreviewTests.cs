using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public sealed class RiskyMinibossTowerCountPreviewTests
    {
        [Test]
        public void DuplicateRiskyVictories_CountTowerOnce()
        {
            var victories = new[]
            {
                ("T01", true), ("T01", true), ("T02", true),
                ("T03", true), ("T04", true), ("T04", true)
            };

            var result = RiskyMinibossTowerCountPreview.Evaluate(victories);
            Assert.That(result.Count, Is.EqualTo(4));
            Assert.That(result.Qualifies, Is.EqualTo(false));
        }

        [Test]
        public void OrdinaryVictories_DoNotCount()
        {
            var ordinary = new[] { ("T01", false), ("T02", false) };
            var mixed = new[]
            {
                ("T01", true), ("T02", true), ("T03", true),
                ("T04", true), ("T05", false)
            };

            var ordinaryResult = RiskyMinibossTowerCountPreview.Evaluate(ordinary);
            var mixedResult = RiskyMinibossTowerCountPreview.Evaluate(mixed);
            Assert.That(ordinaryResult.Count, Is.EqualTo(0));
            Assert.That(ordinaryResult.Qualifies, Is.EqualTo(false));
            Assert.That(mixedResult.Count, Is.EqualTo(4));
            Assert.That(mixedResult.Qualifies, Is.EqualTo(false));
        }

        [TestCase(0, false)]
        [TestCase(4, false)]
        [TestCase(5, true)]
        [TestCase(6, true)]
        public void DistinctRiskyVictories_QualifyFromFive(int count, bool qualifies)
        {
            var all = new[]
            {
                ("T01", true), ("T02", true), ("T03", true),
                ("T04", true), ("T05", true), ("T06", true)
            };
            var victories = new (string, bool)[count];
            System.Array.Copy(all, victories, count);

            var result = RiskyMinibossTowerCountPreview.Evaluate(victories);
            Assert.That(result.Count, Is.EqualTo(count));
            Assert.That(result.Qualifies, Is.EqualTo(qualifies));
        }
    }
}
