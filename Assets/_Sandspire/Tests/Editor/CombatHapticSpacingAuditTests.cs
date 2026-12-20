using System;
using NUnit.Framework;
using Audit = Sandspire.Editor.CombatHapticSpacingAudit;

namespace Sandspire.Tests.Editor
{
    public sealed class CombatHapticSpacingAuditTests
    {
        private static TimeSpan Ms(double value) => TimeSpan.FromMilliseconds(value);

        private static Audit.Capture Capture(string identity, params TimeSpan[] emissions)
        {
            return new Audit.Capture(identity, emissions);
        }

        [Test]
        public void SubThresholdGaps_ReportEveryConsecutivePair()
        {
            var findings = Audit.Audit(new[] { Capture("first", Ms(0), Ms(49), Ms(49), Ms(98)) });
            Assert.That(findings.Count, Is.EqualTo(3));
            for (var i = 0; i < findings.Count; i++) Assert.That(findings[i].Identity, Is.EqualTo("first"));
            Assert.That(findings[0].Previous, Is.EqualTo(Ms(0)));
            Assert.That(findings[0].Current, Is.EqualTo(Ms(49)));
            Assert.That(findings[0].Gap, Is.EqualTo(Ms(49)));
            Assert.That(findings[1].Previous, Is.EqualTo(Ms(49)));
            Assert.That(findings[1].Current, Is.EqualTo(Ms(49)));
            Assert.That(findings[1].Gap, Is.EqualTo(TimeSpan.Zero));
            Assert.That(findings[2].Previous, Is.EqualTo(Ms(49)));
            Assert.That(findings[2].Current, Is.EqualTo(Ms(98)));
            Assert.That(findings[2].Gap, Is.EqualTo(Ms(49)));
        }

        [Test]
        public void FiftyMillisecondGap_ReportsNoFinding()
        {
            Assert.That(Audit.Audit(new[] { Capture("threshold", Ms(0), Ms(50)) }), Is.Empty);
        }

        [Test]
        public void SeparateCaptures_CompareOnlyWithinEachCapture()
        {
            var findings = Audit.Audit(new[]
            {
                Capture("empty"), Capture("single", Ms(100)), Capture("first", Ms(0), Ms(100)),
                Capture("later", Ms(101), Ms(120))
            });
            Assert.That(findings.Count, Is.EqualTo(1));
            Assert.That(findings[0].Identity, Is.EqualTo("later"));
            Assert.That(findings[0].Previous, Is.EqualTo(Ms(101)));
            Assert.That(findings[0].Current, Is.EqualTo(Ms(120)));
            Assert.That(findings[0].Gap, Is.EqualTo(Ms(19)));
        }

        [Test]
        public void MultiPulseEffect_UsesOneEmissionTimestamp()
        {
            var multiPulseStart = Ms(100);
            var findings = Audit.Audit(new[] { Capture("multi-pulse", multiPulseStart, Ms(149)) });
            Assert.That(findings.Count, Is.EqualTo(1));
            Assert.That(findings[0].Previous, Is.EqualTo(multiPulseStart));
            Assert.That(findings[0].Current, Is.EqualTo(Ms(149)));
            Assert.That(findings[0].Gap, Is.EqualTo(Ms(49)));
        }

        [Test]
        public void DescendingTimestamp_IsRejected()
        {
            Assert.Throws<ArgumentException>(() => Audit.Audit(new[] { Capture("bad", Ms(50), Ms(49)) }));
            Assert.Throws<ArgumentException>(() => Audit.Audit(new[] { Capture("negative", Ms(-1)) }));
        }
    }
}
