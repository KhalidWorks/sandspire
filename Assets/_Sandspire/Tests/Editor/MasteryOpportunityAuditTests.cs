using NUnit.Framework;
using Sandspire.Editor;
using Audit = Sandspire.Editor.MasteryOpportunityAudit;

namespace Sandspire.Tests.Editor
{
    public class MasteryOpportunityAuditTests
    {
        [TestCase("T03", 6)]
        [TestCase("T04", 3)]
        [TestCase("T06", 4)]
        [TestCase("T08", 5)]
        public void AuthoredCounts_ApplyInclusiveTowerTargets(string tower, int minimum)
        {
            var findings = Audit.Evaluate(new[]
            {
                new Audit.Route(tower, "exact", minimum),
                new Audit.Route(tower, "above", minimum + 1),
                new Audit.Route(tower, "below", minimum - 1)
            });
            Assert.That(findings.Count, Is.EqualTo(1));
            Assert.That(findings[0].RouteId, Is.EqualTo("below"));
            Assert.That(findings[0].RequiredMinimum, Is.EqualTo(minimum));
            Assert.That(findings[0].SuppliedCount, Is.EqualTo(minimum - 1));
            Assert.That(findings[0].Kind, Is.EqualTo(Audit.FindingKind.InsufficientCount));
        }

        [Test]
        public void SeparateRoutes_ReportOnlyTheirOwnShortfalls()
        {
            var findings = Audit.Evaluate(new[]
            {
                new Audit.Route("T03", "surplus", 20),
                new Audit.Route("T03", "shared", 5),
                new Audit.Route("T04", "shared", 3),
                new Audit.Route("T06", "shared", 2)
            });
            Assert.That(findings.Count, Is.EqualTo(2));
            Assert.That(findings[0].TowerId, Is.EqualTo("T03"));
            Assert.That(findings[0].RouteId, Is.EqualTo("shared"));
            Assert.That(findings[1].TowerId, Is.EqualTo("T06"));
            Assert.That(findings[1].RouteId, Is.EqualTo("shared"));
        }

        [Test]
        public void MissingCounts_ReportMissingAndKeepZeroDistinct()
        {
            var findings = Audit.Evaluate(new[]
            {
                new Audit.Route("T03", "a", null),
                new Audit.Route("T04", "b", null),
                new Audit.Route("T06", "c", null),
                new Audit.Route("T08", "d", null),
                new Audit.Route("T03", "zero", 0)
            });
            var towers = new[] { "T03", "T04", "T06", "T08" };
            var routes = new[] { "a", "b", "c", "d" };
            var minimums = new[] { 6, 3, 4, 5 };
            Assert.That(findings.Count, Is.EqualTo(5));
            for (int i = 0; i < towers.Length; i++)
            {
                Assert.That(findings[i].TowerId, Is.EqualTo(towers[i]));
                Assert.That(findings[i].RouteId, Is.EqualTo(routes[i]));
                Assert.That(findings[i].RequiredMinimum, Is.EqualTo(minimums[i]));
                Assert.That(findings[i].SuppliedCount, Is.Null);
                Assert.That(findings[i].Kind, Is.EqualTo(Audit.FindingKind.MissingCount));
            }
            Assert.That(findings[4].TowerId, Is.EqualTo("T03"));
            Assert.That(findings[4].RouteId, Is.EqualTo("zero"));
            Assert.That(findings[4].RequiredMinimum, Is.EqualTo(6));
            Assert.That(findings[4].SuppliedCount, Is.EqualTo(0));
            Assert.That(findings[4].Kind, Is.EqualTo(Audit.FindingKind.InsufficientCount));
        }

        [Test]
        public void UnsupportedTower_IsOutsideAuditScope()
        {
            Assert.That(Audit.Evaluate(new[] { new Audit.Route("T01", "route", null) }), Is.Empty);
        }
    }
}
