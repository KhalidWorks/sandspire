using System;
using NUnit.Framework;
using Audit = Sandspire.Editor.VfxConcurrencyBudgetAudit;

namespace Sandspire.Tests.Editor
{
    public class VfxConcurrencyBudgetAuditTests
    {
        private static readonly Audit.Counts Normal = new Audit.Counts(10, 3, 1);
        private static readonly Audit.Counts Boss = new Audit.Counts(20, 8, 4);
        private static Audit.Encounter Encounter(string id, Audit.Tier tier, (int? a, int? b, int? c) counts)
        {
            return new Audit.Encounter(id, tier, new Audit.Counts(counts.a, counts.b, counts.c));
        }
        [Test]
        public void PeaksAtCaps_PassForEachTier()
        {
            var encounters = new[] { Encounter("n", Audit.Tier.Normal, (10, 3, 1)),
                Encounter("b", Audit.Tier.Boss, (20, 8, 4)) };
            Assert.That(Audit.Audit(encounters, Normal, Boss), Is.Empty);
        }
        [Test]
        public void SamePeaks_UseCallerSuppliedTierCaps()
        {
            var encounters = new[] { Encounter("n", Audit.Tier.Normal, (11, 4, 2)),
                Encounter("b", Audit.Tier.Boss, (11, 4, 2)) };
            var results = Audit.Audit(encounters, Normal, Boss);
            Assert.That(results.Count, Is.EqualTo(3));
            Check(results[0], new Audit.Finding(Encounter("n", Audit.Tier.Normal, (0, 0, 0)),
                Audit.Metric.Particles, Audit.Reason.Exceeded, (10, 11)));
            Check(results[1], new Audit.Finding(Encounter("n", Audit.Tier.Normal, (0, 0, 0)),
                Audit.Metric.Shatters, Audit.Reason.Exceeded, (3, 4)));
            Check(results[2], new Audit.Finding(Encounter("n", Audit.Tier.Normal, (0, 0, 0)),
                Audit.Metric.LargeSmoke, Audit.Reason.Exceeded, (1, 2)));
        }
        [Test]
        public void MissingPeaks_ReportEachGapAndCheckOtherMetrics()
        {
            var encounters = new[] { Encounter("partial", Audit.Tier.Normal, (null, 4, 0)),
                Encounter("all", Audit.Tier.Normal, (null, null, null)),
                Encounter("smoke", Audit.Tier.Normal, (0, 0, null)) };
            var results = Audit.Audit(encounters, Normal, Boss);
            Assert.That(results.Count, Is.EqualTo(6));
            Check(results[0], new Audit.Finding(Encounter("partial", Audit.Tier.Normal, (0, 0, 0)),
                Audit.Metric.Particles, Audit.Reason.Missing, (10, null)));
            Check(results[1], new Audit.Finding(Encounter("partial", Audit.Tier.Normal, (0, 0, 0)),
                Audit.Metric.Shatters, Audit.Reason.Exceeded, (3, 4)));
            Check(results[2], new Audit.Finding(Encounter("all", Audit.Tier.Normal, (0, 0, 0)),
                Audit.Metric.Particles, Audit.Reason.Missing, (10, null)));
            Check(results[3], new Audit.Finding(Encounter("all", Audit.Tier.Normal, (0, 0, 0)),
                Audit.Metric.Shatters, Audit.Reason.Missing, (3, null)));
            Check(results[4], new Audit.Finding(Encounter("all", Audit.Tier.Normal, (0, 0, 0)),
                Audit.Metric.LargeSmoke, Audit.Reason.Missing, (1, null)));
            Check(results[5], new Audit.Finding(Encounter("smoke", Audit.Tier.Normal, (0, 0, 0)),
                Audit.Metric.LargeSmoke, Audit.Reason.Missing, (1, null)));
        }
        private static void Check(Audit.Finding finding, Audit.Finding expected)
        {
            Assert.That(finding.Id, Is.EqualTo(expected.Id));
            Assert.That(finding.Tier, Is.EqualTo(expected.Tier));
            Assert.That(finding.Metric, Is.EqualTo(expected.Metric));
            Assert.That(finding.Reason, Is.EqualTo(expected.Reason));
            Assert.That(finding.Cap, Is.EqualTo(expected.Cap));
            Assert.That(finding.Observed, Is.EqualTo(expected.Observed));
        }
        [Test]
        public void InvalidBudgetInputs_ThrowArgumentOutOfRange()
        {
            var invalid = new[] { new Audit.Counts(-1, 0, 0), new Audit.Counts(0, -1, 0),
                new Audit.Counts(0, 0, -1) };
            foreach (var counts in invalid)
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => Audit.Audit(
                    new[] { new Audit.Encounter("x", Audit.Tier.Normal, counts) }, Normal, Boss));
                Assert.Throws<ArgumentOutOfRangeException>(() => Audit.Audit(
                    Array.Empty<Audit.Encounter>(), counts, Boss));
                Assert.Throws<ArgumentOutOfRangeException>(() => Audit.Audit(
                    Array.Empty<Audit.Encounter>(), Normal, counts));
            }
            Assert.Throws<ArgumentOutOfRangeException>(() => Audit.Audit(
                new[] { Encounter("x", (Audit.Tier)99, (0, 0, 0)) }, Normal, Boss));
        }
    }
}
