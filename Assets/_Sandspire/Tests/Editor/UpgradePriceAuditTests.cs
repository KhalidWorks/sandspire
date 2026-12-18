using System;
using System.Numerics;
using NUnit.Framework;
using static Sandspire.Editor.UpgradePriceAudit;

namespace Sandspire.Tests.Editor
{
    public sealed class UpgradePriceAuditTests
    {
        private static Gold G(long n, long d = 1) => new Gold(n, d);

        private static void EqualGold(Gold actual, long n, long d = 1)
        {
            Assert.That(actual.Numerator, Is.EqualTo(new BigInteger(n)));
            Assert.That(actual.Denominator, Is.EqualTo(new BigInteger(d)));
        }

        [Test]
        public void FixedSchedule_PreservesPricesAndComparesTargets()
        {
            var prices = new[] { G(4), G(0), G(7, 2) };
            var targets = new Targets(G(8), new[] { G(4), G(1), G(3) });
            var report = FixedSchedule(prices, targets);
            prices[0] = G(99);
            EqualGold(report.Prices[0], 4);
            EqualGold(report.Prices[1], 0);
            EqualGold(report.Prices[2], 7, 2);
            EqualGold(report.Total, 15, 2);
            EqualGold(report.TotalDifference.Value, -1, 2);
            EqualGold(report.LevelDifferences[0], 0);
            EqualGold(report.LevelDifferences[1], -1);
            EqualGold(report.LevelDifferences[2], 1, 2);
            Assert.That(report.Targets, Is.SameAs(targets));
            EqualGold(report.Targets.Total.Value, 8);
            Assert.That(report.FractionalLevels, Is.EqualTo(new[] { 3 }));
        }

        [Test]
        public void RationalCurve_ReportsExactPricesAndFractionalLevels()
        {
            var report = RationalCurve(1, G(1, 3), 4, new Targets(G(6)));
            EqualGold(report.Prices[0], 1);
            EqualGold(report.Prices[1], 4, 3);
            EqualGold(report.Prices[2], 5, 3);
            EqualGold(report.Prices[3], 2);
            EqualGold(report.Total, 6);
            EqualGold(report.TotalDifference.Value, 0);
            Assert.That(report.FractionalLevels, Is.EqualTo(new[] { 2, 3 }));
        }

        [Test]
        public void InvalidInputs_AreRejected()
        {
            Report report = null;
            Assert.Throws<ArgumentNullException>(() => report = FixedSchedule(null));
            Assert.Throws<ArgumentException>(() => report = FixedSchedule(Array.Empty<Gold>()));
            Assert.Throws<ArgumentException>(() => report = FixedSchedule(new[] { G(-1) }));
            Assert.Throws<ArgumentException>(() => report = FixedSchedule(new[] { default(Gold) }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new Gold(1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => report = RationalCurve(1, G(1), 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => report = RationalCurve(-1, G(1), 1));
            Assert.Throws<ArgumentException>(() => report = RationalCurve(1, default, 1));
            Assert.Throws<ArgumentException>(() => report = RationalCurve(1, G(-2), 2));
            Assert.Throws<ArgumentException>(() => new Targets(G(-1)));
            Assert.Throws<ArgumentException>(() => new Targets(null, new[] { G(-1) }));
            Assert.Throws<ArgumentException>(() => report = FixedSchedule(new[] { G(1) },
                new Targets(null, Array.Empty<Gold>())));
            Assert.That(report, Is.Null);
            EqualGold(FixedSchedule(new[] { G(0) }, new Targets(G(0))).Total, 0);
        }

        [Test]
        public void SwordPower_ReportsPublishedTargetVariance()
        {
            var report = RationalCurve(90, G(7, 20), 10, new Targets(G(2318)));
            EqualGold(report.Total, 4635, 2);
            EqualGold(report.TotalDifference.Value, -1, 2);
            Assert.That(report.FractionalLevels, Is.EqualTo(new[] { 2, 4, 6, 8, 10 }));
        }
    }
}
