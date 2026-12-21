using System;
using NUnit.Framework;
using static Sandspire.Editor.TowerTimingSummary;

namespace Sandspire.Tests.Editor
{
    public sealed class TowerTimingSummaryTests
    {
        [Test]
        public void OddCount_UsesMiddleElapsedSample()
        {
            var result = Calculate(new[] { new Sample(Outcome.Completed, 9), new Sample(Outcome.Completed, 1),
                new Sample(Outcome.Completed, 5) });
            Assert.That(result.Completed.Count, Is.EqualTo(3));
            Assert.That(result.Completed.Median, Is.EqualTo(5));
        }

        [Test]
        public void EvenCount_AveragesMiddleElapsedSamples()
        {
            var result = Calculate(new[] { new Sample(Outcome.Failed, 8), new Sample(Outcome.Failed, 3),
                new Sample(Outcome.Failed, 2), new Sample(Outcome.Failed, 4) });
            Assert.That(result.Failed.Count, Is.EqualTo(4));
            Assert.That(result.Failed.Median, Is.EqualTo(3.5));
        }

        [Test]
        public void MixedOutcomes_KeepElapsedGroupsSeparate()
        {
            var result = Calculate(new[] { new Sample(Outcome.Completed, 10), new Sample(Outcome.Failed, 2),
                new Sample(Outcome.Completed, 20), new Sample(Outcome.Failed, 4) });
            Assert.That(result.Completed.Count, Is.EqualTo(2));
            Assert.That(result.Completed.Median, Is.EqualTo(15));
            Assert.That(result.Failed.Count, Is.EqualTo(2));
            Assert.That(result.Failed.Median, Is.EqualTo(3));
        }

        [Test]
        public void NoninteractiveSamples_ReportSeparateMedianAndCount()
        {
            var result = Calculate(new[] { new Sample(Outcome.Completed, 10, 0), new Sample(Outcome.Failed, 8, 4),
                new Sample(Outcome.Completed, 20, 2), new Sample(Outcome.Failed, 6) });
            Assert.That(result.Noninteractive.Count, Is.EqualTo(3));
            Assert.That(result.Noninteractive.Median, Is.EqualTo(2));
            Assert.That(result.Completed.Count, Is.EqualTo(2));
            Assert.That(result.Completed.Median, Is.EqualTo(15));
            Assert.That(result.Failed.Count, Is.EqualTo(2));
            Assert.That(result.Failed.Median, Is.EqualTo(7));
        }

        [Test]
        public void AbsentGroups_ReportZeroCountAndUnavailableMedian()
        {
            var completed = Calculate(new[] { new Sample(Outcome.Completed, 1) });
            var failed = Calculate(new[] { new Sample(Outcome.Failed, 1) });
            var empty = Calculate(Array.Empty<Sample>());
            AssertAbsent(completed.Failed);
            AssertAbsent(completed.Noninteractive);
            AssertAbsent(failed.Completed);
            AssertAbsent(failed.Noninteractive);
            AssertAbsent(empty.Completed);
            AssertAbsent(empty.Failed);
            AssertAbsent(empty.Noninteractive);
        }

        [Test]
        public void InvalidSamples_AreRejected()
        {
            Assert.Throws<ArgumentNullException>(() => Calculate(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(new[] { new Sample((Outcome)99, 1) }));
            foreach (double value in new[] { -1d, double.NaN, double.PositiveInfinity, double.NegativeInfinity })
            {
                Assert.Throws<ArgumentOutOfRangeException>(() =>
                    Calculate(new[] { new Sample(Outcome.Completed, value) }));
                Assert.Throws<ArgumentOutOfRangeException>(() =>
                    Calculate(new[] { new Sample(Outcome.Failed, 1, value) }));
            }
            Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(new[] { new Sample(Outcome.Completed, 1, 2) }));
        }

        private static void AssertAbsent(Group group)
        {
            Assert.That(group.Count, Is.EqualTo(0));
            Assert.That(group.Median, Is.Null);
        }
    }
}
