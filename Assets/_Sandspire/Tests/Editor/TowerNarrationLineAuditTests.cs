using System;
using NUnit.Framework;
using Sandspire.Editor;
using Sandspire.Foundation;
using NarrationCue = Sandspire.Editor.TowerNarrationLineAudit.NarrationCue;
using NarrationCueGroup = Sandspire.Editor.TowerNarrationLineAudit.NarrationCueGroup;

namespace Sandspire.Tests.Editor
{
    public class TowerNarrationLineAuditTests
    {
        private static NarrationCueGroup Group(string tower, string locale, params NarrationCue[] cues)
            => new NarrationCueGroup(new ContentId(tower), locale, cues);
        private static NarrationCue Spoken(string subtitle = "line") => new NarrationCue(true, subtitle);

        [Test]
        public void SpokenLineLimit_ReportsOnlyTotalsAboveTwo()
        {
            var two = Group("T01", "ar", Spoken(), Spoken());
            Assert.That(TowerNarrationLineAudit.Audit(new[] { two }).Count, Is.EqualTo(0));
            var findings = TowerNarrationLineAudit.Audit(new[] { two, Group("T01", "ar", Spoken()) });
            Assert.That(findings.Count, Is.EqualTo(1));
            Assert.That(findings[0].TowerId, Is.EqualTo(new ContentId("T01")));
            Assert.That(findings[0].Locale, Is.EqualTo("ar"));
            Assert.That(findings[0].SpokenLineCount, Is.EqualTo(3));
        }

        [Test]
        public void SubtitleWraps_DoNotIncreaseSpokenCount()
        {
            var group = Group("T01", "ar", Spoken("one\ntwo\nthree!"), Spoken(),
                new NarrationCue(false, "subtitle\nonly"));
            Assert.That(TowerNarrationLineAudit.Audit(new[] { group }).Count, Is.EqualTo(0));
        }

        [Test]
        public void DifferentTowers_AreCountedIndependently()
        {
            var findings = TowerNarrationLineAudit.Audit(new[] {
                Group("T01", "ar", Spoken(), Spoken()), Group("T02", "ar", Spoken(), Spoken(), Spoken()) });
            Assert.That(findings.Count, Is.EqualTo(1));
            Assert.That(findings[0].TowerId, Is.EqualTo(new ContentId("T02")));
            Assert.That(findings[0].SpokenLineCount, Is.EqualTo(3));
        }

        [Test]
        public void DifferentLocales_AreCountedIndependently()
        {
            var findings = TowerNarrationLineAudit.Audit(new[] {
                Group("T01", "ar", Spoken(), Spoken()), Group("T01", "en", Spoken(), Spoken(), Spoken()) });
            Assert.That(findings.Count, Is.EqualTo(1));
            Assert.That(findings[0].Locale, Is.EqualTo("en"));
            Assert.That(findings[0].SpokenLineCount, Is.EqualTo(3));
        }

        [Test]
        public void EmptyInput_ReturnsNoFindings()
        {
            Assert.That(TowerNarrationLineAudit.Audit(Array.Empty<NarrationCueGroup>()).Count, Is.EqualTo(0));
        }
    }
}
