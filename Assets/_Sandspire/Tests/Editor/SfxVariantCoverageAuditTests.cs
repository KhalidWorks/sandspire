using System;
using NUnit.Framework;
using Sandspire.Editor;
using CueGroup = Sandspire.Editor.SfxVariantCoverageAudit.CueGroup;

namespace Sandspire.Tests.Editor
{
    public sealed class SfxVariantCoverageAuditTests
    {
        [Test]
        public void RepeatedClipIds_ReportOnlyBelowMinimumCues()
        {
            var groups = new[]
            {
                new CueGroup("first", new[] { "a", "a", "b" }),
                new CueGroup("second", new[] { "a", "b", "c", "d" }),
                new CueGroup("third", Array.Empty<string>()),
                new CueGroup("fourth", new[] { "a", "A", "b" })
            };
            Assert.That(SfxVariantCoverageAudit.FindBelowMinimum(groups, 3), Is.EqualTo(new[] { "first", "third" }));
            Assert.That(SfxVariantCoverageAudit.FindBelowMinimum(Array.Empty<CueGroup>(), 3), Is.Empty);
        }

        [TestCase(2)]
        [TestCase(4)]
        public void ExactCallerMinimum_Passes(int minimum)
        {
            var clips = minimum == 2 ? new[] { "a", "b" } : new[] { "a", "b", "c", "d" };
            Assert.That(SfxVariantCoverageAudit.FindBelowMinimum(new[] { new CueGroup("cue", clips) }, minimum),
                Is.Empty);
        }

        [Test]
        public void InvalidCueInputs_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => SfxVariantCoverageAudit.FindBelowMinimum(null, 3));
            Assert.Throws<ArgumentException>(
                () => SfxVariantCoverageAudit.FindBelowMinimum(Array.Empty<CueGroup>(), 0));
            Assert.Throws<ArgumentException>(
                () => SfxVariantCoverageAudit.FindBelowMinimum(Array.Empty<CueGroup>(), -1));
            Assert.Throws<ArgumentException>(() => Audit(new CueGroup[] { null }));
            Assert.Throws<ArgumentNullException>(() => Audit(new[] { new CueGroup("cue", null) }));
            Assert.Throws<ArgumentException>(() => Audit(new[] { new CueGroup(null, Array.Empty<string>()) }));
            Assert.Throws<ArgumentException>(() => Audit(new[] { new CueGroup(" \t", Array.Empty<string>()) }));
            Assert.Throws<ArgumentException>(() => Audit(new[] { new CueGroup("cue", new string[] { null }) }));
            Assert.Throws<ArgumentException>(() => Audit(new[] { new CueGroup("cue", new[] { " " }) }));
            Assert.Throws<ArgumentException>(() => Audit(new[]
            {
                new CueGroup("cue", Array.Empty<string>()), new CueGroup("cue", Array.Empty<string>())
            }));
        }

        private static void Audit(CueGroup[] groups)
        {
            SfxVariantCoverageAudit.FindBelowMinimum(groups, 3);
        }
    }
}
