using NUnit.Framework;
using Audit = Sandspire.Editor.SceneRenderBudgetAudit;

namespace Sandspire.Tests.Editor
{
    public sealed class SceneRenderBudgetAuditTests
    {
        private static Audit.Counts Counts(int? a, int? b, int? c) => new Audit.Counts(a, b, c);
        private static Audit.Sample Sample(string id, Audit.Scenario scenario, Audit.Counts counts) =>
            new Audit.Sample(id, scenario, counts);

        [Test]
        public void CountsAtCeilings_ReturnNoFindings()
        {
            var normal = Counts(0, 5, 6);
            var boss = Counts(7, 8, 9);
            var samples = new[] { Sample("normal", Audit.Scenario.NormalCombat, normal),
                Sample("boss", Audit.Scenario.Boss, boss) };
            Assert.That(Audit.Audit(samples, normal, boss), Is.Empty);
        }

        [Test]
        public void SameCounts_UseScenarioCeilings()
        {
            var normal = Counts(10, 20, 30);
            var boss = Counts(11, 21, 31);
            var samples = new[] { Sample("n", Audit.Scenario.NormalCombat, boss),
                Sample("b", Audit.Scenario.Boss, boss) };
            var findings = Audit.Audit(samples, normal, boss);
            Assert.That(findings.Count, Is.EqualTo(3));
            var metrics = new[] { Audit.Metric.VisibleTriangles, Audit.Metric.DrawCalls, Audit.Metric.SetPassCalls };
            var counts = new[] { 11, 21, 31 };
            var ceilings = new[] { 10, 20, 30 };
            for (var i = 0; i < 3; i++)
            {
                Assert.That(findings[i].SampleId, Is.EqualTo("n"));
                Assert.That(findings[i].Scenario, Is.EqualTo(Audit.Scenario.NormalCombat));
                Assert.That(findings[i].Metric, Is.EqualTo(metrics[i]));
                Assert.That(findings[i].Reason, Is.EqualTo(Audit.Reason.Exceeded));
                Assert.That(findings[i].Count, Is.EqualTo(counts[i]));
                Assert.That(findings[i].Ceiling, Is.EqualTo(ceilings[i]));
            }
        }

        [Test]
        public void MissingCounts_ReportEachMetricAndContinue()
        {
            var limits = Counts(1, 1, 1);
            var samples = new[] { Sample("a", Audit.Scenario.NormalCombat, Counts(null, 2, null)),
                Sample("b", Audit.Scenario.Boss, Counts(1, null, 1)) };
            var findings = Audit.Audit(samples, limits, limits);
            Assert.That(findings.Count, Is.EqualTo(4));
            var ids = new[] { "a", "a", "a", "b" };
            var metrics = new[] { Audit.Metric.VisibleTriangles, Audit.Metric.DrawCalls,
                Audit.Metric.SetPassCalls, Audit.Metric.DrawCalls };
            var reasons = new[] { Audit.Reason.Missing, Audit.Reason.Exceeded, Audit.Reason.Missing,
                Audit.Reason.Missing };
            for (var i = 0; i < 4; i++)
            {
                Assert.That(findings[i].SampleId, Is.EqualTo(ids[i]));
                Assert.That(findings[i].Metric, Is.EqualTo(metrics[i]));
                Assert.That(findings[i].Reason, Is.EqualTo(reasons[i]));
            }
        }

        [Test]
        public void InvalidInputs_ThrowArgumentException()
        {
            var limits = Counts(1, 1, 1);
            Assert.Throws<System.ArgumentException>(() => Audit.Audit(
                new[] { Sample(" ", Audit.Scenario.NormalCombat, limits) }, limits, limits));
            Assert.Throws<System.ArgumentException>(() => Audit.Audit(
                new[] { Sample("a", (Audit.Scenario)99, limits) }, limits, limits));
            Assert.Throws<System.ArgumentException>(() => Audit.Audit(
                new[] { Sample("a", Audit.Scenario.Boss, Counts(1, -1, 1)) }, limits, limits));
            Assert.Throws<System.ArgumentException>(() => Audit.Audit(
                new Audit.Sample[0], limits, Counts(1, 1, -1)));
            Assert.Throws<System.ArgumentException>(() => Audit.Audit(
                new Audit.Sample[0], Counts(null, 1, 1), limits));
        }
    }
}
