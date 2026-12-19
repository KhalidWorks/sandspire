using System.Collections.Generic;
using NUnit.Framework;
using Audit = Sandspire.Editor.NarrationClipDurationAudit;

namespace Sandspire.Tests.Editor
{
    public sealed class NarrationClipDurationAuditTests
    {
        [Test]
        public void ExactEndpoints_ReturnNoFindings()
        {
            var clips = new[] { new Audit.Clip("min", "opening", 20), new Audit.Clip("max", "opening", 30) };
            var bounds = new Dictionary<string, Audit.Bounds> { ["opening"] = new Audit.Bounds(20, 30) };

            Assert.That(Audit.Audit(clips, bounds), Is.Empty);
        }

        [Test]
        public void OutsideBounds_ReportsExactClipIdsInOrder()
        {
            var clips = new[]
            {
                new Audit.Clip("below", "opening", 19.999999),
                new Audit.Clip("valid", "opening", 25),
                new Audit.Clip("above", "opening", 30.000001)
            };
            var bounds = new Dictionary<string, Audit.Bounds> { ["opening"] = new Audit.Bounds(20, 30) };

            var findings = Audit.Audit(clips, bounds);
            Assert.That(findings.Count, Is.EqualTo(2));
            Assert.That(findings[0].Id, Is.EqualTo("below"));
            Assert.That(findings[1].Id, Is.EqualTo("above"));
            Assert.That(findings[0].Reason, Is.EqualTo(Audit.Reason.OutOfRange));
            Assert.That(findings[1].Reason, Is.EqualTo(Audit.Reason.OutOfRange));
        }

        [Test]
        public void SameDurationAcrossRoles_UsesEachRolesBounds()
        {
            var clips = new[] { new Audit.Clip("a", "entry", 8), new Audit.Clip("b", "ending", 8) };
            var bounds = new Dictionary<string, Audit.Bounds>
            {
                ["entry"] = new Audit.Bounds(5, 10),
                ["ending"] = new Audit.Bounds(3, 6)
            };

            var findings = Audit.Audit(clips, bounds);
            Assert.That(findings.Count, Is.EqualTo(1));
            Assert.That(findings[0].Id, Is.EqualTo("b"));
            Assert.That(findings[0].Role, Is.EqualTo("ending"));
            Assert.That(findings[0].Reason, Is.EqualTo(Audit.Reason.OutOfRange));
        }

        [Test]
        public void MissingRoleBounds_ReportsDistinctFindingAndContinues()
        {
            var clips = new[] { new Audit.Clip("a", "support", 4), new Audit.Clip("b", "entry", 11) };
            var bounds = new Dictionary<string, Audit.Bounds> { ["entry"] = new Audit.Bounds(5, 10) };

            var findings = Audit.Audit(clips, bounds);
            Assert.That(findings.Count, Is.EqualTo(2));
            Assert.That(findings[0].Id, Is.EqualTo("a"));
            Assert.That(findings[0].Role, Is.EqualTo("support"));
            Assert.That(findings[0].Reason, Is.EqualTo(Audit.Reason.MissingRoleBounds));
            Assert.That(findings[1].Id, Is.EqualTo("b"));
            Assert.That(findings[1].Role, Is.EqualTo("entry"));
            Assert.That(findings[1].Reason, Is.EqualTo(Audit.Reason.OutOfRange));
        }

        [Test]
        public void EmptyBatch_ReturnsNoFindings()
        {
            var bounds = new Dictionary<string, Audit.Bounds>();
            Assert.That(Audit.Audit(new Audit.Clip[0], bounds), Is.Empty);
        }
    }
}
