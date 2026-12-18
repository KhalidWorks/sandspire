using System;
using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public sealed class CampaignPacingEstimateTests
    {
        [Test]
        public void PublishedSchedule_MatchesCumulativeAndPublishedTotals()
        {
            int[] schedule = { 1, 2, 2, 3, 3, 3, 4, 4, 5, 6 };
            int[] expected = { 1, 3, 5, 8, 11, 14, 18, 22, 27, 33 };
            var perAttempt = TimeSpan.FromSeconds(330);
            var result = CampaignPacingEstimate.Calculate(
                schedule, perAttempt, TimeSpan.FromHours(4), TimeSpan.FromHours(7));
            Assert.That(result.Prefixes.Count, Is.EqualTo(expected.Length));
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.That(result.Prefixes[i].Attempts, Is.EqualTo(expected[i]));
                Assert.That(result.Prefixes[i].Playtime,
                    Is.EqualTo(TimeSpan.FromTicks(perAttempt.Ticks * expected[i])));
            }
            // GDD §9.9: 33 attempts, about three hours net; the full target includes menus, upgrades and scenes.
            Assert.That(result.TotalAttempts, Is.EqualTo(33), "Published aggregate versus computed attempts");
            Assert.That(result.TotalPlaytime, Is.EqualTo(TimeSpan.FromSeconds(10890)));
            Assert.That(result.Position, Is.EqualTo(CampaignPacingEstimate.TargetPosition.Below));
        }

        [Test]
        public void InvalidInputs_ThrowArgumentExceptions()
        {
            var one = TimeSpan.FromTicks(1);
            var valid = new[] { 1 };
            Assert.Throws<ArgumentNullException>(() => CampaignPacingEstimate.Calculate(null, one, one, one));
            Assert.Throws<ArgumentException>(() => CampaignPacingEstimate.Calculate(Array.Empty<int>(), one, one, one));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                CampaignPacingEstimate.Calculate(new[] { 0 }, one, one, one));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                CampaignPacingEstimate.Calculate(new[] { -1 }, one, one, one));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                CampaignPacingEstimate.Calculate(valid, TimeSpan.Zero, one, one));
            Assert.Throws<ArgumentOutOfRangeException>(() => CampaignPacingEstimate.Calculate(valid, -one, one, one));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                CampaignPacingEstimate.Calculate(valid, one, TimeSpan.Zero, one));
            Assert.Throws<ArgumentOutOfRangeException>(() => CampaignPacingEstimate.Calculate(valid, one, -one, one));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                CampaignPacingEstimate.Calculate(valid, one, one, TimeSpan.Zero));
            Assert.Throws<ArgumentOutOfRangeException>(() => CampaignPacingEstimate.Calculate(valid, one, one, -one));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                CampaignPacingEstimate.Calculate(valid, one, one + one, one));
        }

        [Test]
        public void OverflowingTotals_ThrowOverflowException()
        {
            var one = TimeSpan.FromTicks(1);
            Assert.Throws<OverflowException>(() =>
                CampaignPacingEstimate.Calculate(new[] { int.MaxValue, 1 }, one, one, one));
            Assert.Throws<OverflowException>(() =>
                CampaignPacingEstimate.Calculate(new[] { 2 }, TimeSpan.MaxValue, one, one));
        }

        [TestCase(9, 10, 20, CampaignPacingEstimate.TargetPosition.Below)]
        [TestCase(10, 10, 20, CampaignPacingEstimate.TargetPosition.Within)]
        [TestCase(20, 10, 20, CampaignPacingEstimate.TargetPosition.Within)]
        [TestCase(21, 10, 20, CampaignPacingEstimate.TargetPosition.Above)]
        [TestCase(9, 10, 10, CampaignPacingEstimate.TargetPosition.Below)]
        [TestCase(10, 10, 10, CampaignPacingEstimate.TargetPosition.Within)]
        [TestCase(11, 10, 10, CampaignPacingEstimate.TargetPosition.Above)]
        public void TargetBoundaries_AreInclusive(int ticks, int lower, int upper,
            CampaignPacingEstimate.TargetPosition expected)
        {
            var result = CampaignPacingEstimate.Calculate(new[] { 1 }, TimeSpan.FromTicks(ticks),
                TimeSpan.FromTicks(lower), TimeSpan.FromTicks(upper));
            Assert.That(result.Position, Is.EqualTo(expected));
        }
    }
}
