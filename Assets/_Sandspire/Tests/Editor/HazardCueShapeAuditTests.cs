using NUnit.Framework;
using Sandspire.Editor;
using Audit = Sandspire.Editor.HazardCueShapeAudit;

namespace Sandspire.Tests.Editor
{
    public sealed class HazardCueShapeAuditTests
    {
        [Test]
        public void SharedShapeAcrossTowers_ReportsNoAmbiguity()
        {
            var records = new[]
            {
                new Audit.Record("T01", Audit.CueState.IncomingAttack, "circle"),
                new Audit.Record("T01", Audit.CueState.IncomingAttack, "circle"),
                new Audit.Record("T02", Audit.CueState.ActiveAttack, "circle"),
                new Audit.Record("T01", Audit.CueState.SafeZone, "Circle"),
                new Audit.Record("t01", Audit.CueState.SafeZone, "circle")
            };
            Assert.That(Audit.Inspect(records), Is.Empty);
        }

        [TestCase(Audit.CueState.IncomingAttack, Audit.CueState.ActiveAttack)]
        [TestCase(Audit.CueState.IncomingAttack, Audit.CueState.SafeZone)]
        [TestCase(Audit.CueState.ActiveAttack, Audit.CueState.SafeZone)]
        public void SharedShapeAcrossStatesWithinTower_ReportsAmbiguity(Audit.CueState first, Audit.CueState second)
        {
            var records = new[]
            {
                new Audit.Record("T01", first, "shape"),
                new Audit.Record("T01", second, "shape"),
                new Audit.Record("T01", first, "shape"),
                new Audit.Record("T01", second, "shape")
            };
            var findings = Audit.Inspect(records);
            Assert.That(findings.Count, Is.EqualTo(1));
            Assert.That(findings[0].Kind, Is.EqualTo(Audit.FindingKind.AmbiguousShape));
            Assert.That(findings[0].TowerId, Is.EqualTo("T01"));
            Assert.That(findings[0].ShapeId, Is.EqualTo("shape"));
            Assert.That(findings[0].States, Is.EqualTo(new[] { first, second }));
        }

        [Test]
        public void MissingShape_ReportsAffectedRecord()
        {
            var records = new[]
            {
                new Audit.Record("T01", Audit.CueState.IncomingAttack, null),
                new Audit.Record("T02", Audit.CueState.ActiveAttack, ""),
                new Audit.Record("T01", Audit.CueState.SafeZone, " \t"),
                new Audit.Record("T01", Audit.CueState.ActiveAttack, null)
            };
            var findings = Audit.Inspect(records);
            Assert.That(findings.Count, Is.EqualTo(records.Length));
            for (int i = 0; i < records.Length; i++)
            {
                Assert.That(findings[i].Kind, Is.EqualTo(Audit.FindingKind.MissingShape));
                Assert.That(findings[i].Index, Is.EqualTo(i));
                Assert.That(findings[i].TowerId, Is.EqualTo(records[i].TowerId));
                Assert.That(findings[i].ShapeId, Is.EqualTo(records[i].ShapeId));
                Assert.That(findings[i].States, Is.EqualTo(new[] { records[i].State }));
            }
        }
    }
}
