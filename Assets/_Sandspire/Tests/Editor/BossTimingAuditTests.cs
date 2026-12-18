using System;
using NUnit.Framework;
using static Sandspire.Editor.BossTimingAudit;

namespace Sandspire.Tests.Editor
{
    public sealed class BossTimingAuditTests
    {
        private static Entry Make(long telegraph = 10000000, long exposure = 20000000, long intro = 0,
            TelegraphClass classification = TelegraphClass.Normal) =>
            new Entry("entry", classification, (TimeSpan.FromTicks(telegraph), TimeSpan.FromTicks(exposure),
                TimeSpan.FromTicks(intro)));

        [TestCase(TelegraphClass.Normal, 7000000)]
        [TestCase(TelegraphClass.Strong, 10000000)]
        public void Telegraphs_UseClassMinimums(TelegraphClass classification, long minimum)
        {
            for (long delta = -1; delta <= 1; delta++)
            {
                var results = Audit("boss", Tier.Early,
                    new[] { Make(minimum + delta, classification: classification) });
                Assert.That(results.Count, Is.EqualTo(delta < 0 ? 1 : 0));
                if (delta < 0)
                {
                    Assert.That(results[0].Rule, Is.EqualTo(Rule.Telegraph));
                    Assert.That(results[0].Threshold.Ticks, Is.EqualTo(minimum));
                    Assert.That(results[0].Severity, Is.EqualTo(Severity.Error));
                }
            }
        }

        [TestCase(Tier.Early, 20000000)]
        [TestCase(Tier.Advanced, 15000000)]
        public void Exposure_DistinguishesFloorAndTierTargets(Tier tier, long target)
        {
            foreach (long duration in new[] { 9999999L, 10000000L, target - 1, target, target + 1 })
            {
                var results = Audit("boss", tier, new[] { Make(exposure: duration) });
                Assert.That(results.Count, Is.EqualTo(duration < target ? 1 : 0));
                if (duration >= target) continue;
                Assert.That(results[0].Rule, Is.EqualTo(Rule.Exposure));
                Assert.That(results[0].Severity, Is.EqualTo(duration < 10000000 ? Severity.Error : Severity.Warning));
                Assert.That(results[0].Threshold.Ticks, Is.EqualTo(duration < 10000000 ? 10000000 : target));
                Assert.That(results[0].TierTarget.Ticks, Is.EqualTo(target));
                Assert.That(results[0].Actual.Ticks, Is.EqualTo(duration));
            }
        }

        [Test]
        public void Intro_RejectsThreeSecondsAndAbove()
        {
            for (long delta = -1; delta <= 1; delta++)
            {
                var results = Audit("boss", Tier.Early, new[] { Make(intro: 30000000 + delta) });
                Assert.That(results.Count, Is.EqualTo(delta >= 0 ? 1 : 0));
                if (delta >= 0)
                {
                    Assert.That(results[0].Rule, Is.EqualTo(Rule.Intro));
                    Assert.That(results[0].Threshold.Ticks, Is.EqualTo(30000000));
                }
            }
        }

        [Test]
        public void InvalidTimingInputs_AreRejected()
        {
            Assert.Throws<ArgumentNullException>(() => Audit("boss", Tier.Early, null));
            Assert.Throws<ArgumentException>(() => Audit(null, Tier.Early, new[] { Make() }));
            Assert.Throws<ArgumentException>(() => Audit(" ", Tier.Early, new[] { Make() }));
            Assert.Throws<ArgumentException>(() => Audit("boss", Tier.Early, new Entry[] { null }));
            Assert.Throws<ArgumentException>(() => Audit("boss", Tier.Early,
                new[] { new Entry("", TelegraphClass.Normal, (TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero)) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Audit("boss", (Tier)99, new[] { Make() }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Audit("boss", Tier.Early,
                new[] { Make(classification: (TelegraphClass)99) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Audit("boss", Tier.Early, new[] { Make(telegraph: -1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Audit("boss", Tier.Early, new[] { Make(exposure: -1) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Audit("boss", Tier.Early, new[] { Make(intro: -1) }));
        }

        [Test]
        public void Findings_PreserveAuthoredIdentityAndOrder()
        {
            var first = new Entry("first", TelegraphClass.Normal,
                (TimeSpan.Zero, TimeSpan.Zero, TimeSpan.FromSeconds(3)));
            var clean = Make();
            var last = new Entry("last", TelegraphClass.Strong,
                (TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1), TimeSpan.Zero));
            var entries = new[] { first, clean, last };
            var results = Audit("B01", Tier.Early, entries);
            var repeat = Audit("B01", Tier.Early, entries);
            Assert.That(results.Count, Is.EqualTo(4));
            var rules = new[] { Rule.Telegraph, Rule.Exposure, Rule.Intro, Rule.Exposure };
            var ids = new[] { "first", "first", "first", "last" };
            var actuals = new[] { TimeSpan.Zero, TimeSpan.Zero, TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(1) };
            for (var i = 0; i < results.Count; i++)
            {
                Assert.That(results[i].BossId, Is.EqualTo("B01"));
                Assert.That(results[i].EntryId, Is.EqualTo(ids[i]));
                Assert.That(results[i].Rule, Is.EqualTo(rules[i]));
                Assert.That(results[i].Actual, Is.EqualTo(actuals[i]));
                Assert.That(repeat[i].EntryId, Is.EqualTo(results[i].EntryId));
                Assert.That(repeat[i].Rule, Is.EqualTo(results[i].Rule));
                Assert.That(repeat[i].Severity, Is.EqualTo(results[i].Severity));
                Assert.That(repeat[i].Actual, Is.EqualTo(results[i].Actual));
                Assert.That(repeat[i].Threshold, Is.EqualTo(results[i].Threshold));
                Assert.That(repeat[i].TierTarget, Is.EqualTo(results[i].TierTarget));
            }
            Assert.That(entries, Is.EqualTo(new[] { first, clean, last }));
            Assert.That(first.Telegraph, Is.EqualTo(TimeSpan.Zero));
            Assert.That(first.Exposure, Is.EqualTo(TimeSpan.Zero));
            Assert.That(first.Intro, Is.EqualTo(TimeSpan.FromSeconds(3)));
            Assert.That(last.Class, Is.EqualTo(TelegraphClass.Strong));
        }
    }
}
