using System;
using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public sealed class DailyChallengeResultOrderPreviewTests
    {
        [Test]
        public void MoreCompletedRooms_RankFirst()
        {
            var first = (2, 1L, TimeSpan.FromTicks(2), "z");
            var second = (1, 2L, TimeSpan.FromTicks(1), "a");
            Assert.That(DailyChallengeResultOrderPreview.Compare(first, second), Is.LessThan(0));
            Assert.That(DailyChallengeResultOrderPreview.Compare(second, first), Is.GreaterThan(0));
        }

        [Test]
        public void EqualRooms_HigherPointsRankFirst()
        {
            var first = (1, 2L, TimeSpan.FromTicks(2), "z");
            var second = (1, 1L, TimeSpan.FromTicks(1), "a");
            Assert.That(DailyChallengeResultOrderPreview.Compare(first, second), Is.LessThan(0));
            Assert.That(DailyChallengeResultOrderPreview.Compare(second, first), Is.GreaterThan(0));
        }

        [Test]
        public void EqualRoomsAndPoints_ShorterDurationRanksFirst()
        {
            var first = (1, 1L, TimeSpan.FromTicks(1), "z");
            var second = (1, 1L, TimeSpan.FromTicks(2), "a");
            Assert.That(DailyChallengeResultOrderPreview.Compare(first, second), Is.LessThan(0));
            Assert.That(DailyChallengeResultOrderPreview.Compare(second, first), Is.GreaterThan(0));
        }

        [Test]
        public void EqualNumericKeys_OrdinalIdRanksFirst()
        {
            var first = (1, 1L, TimeSpan.Zero, "Z");
            var second = (1, 1L, TimeSpan.Zero, "a");
            Assert.That(DailyChallengeResultOrderPreview.Compare(first, second), Is.LessThan(0));
            Assert.That(DailyChallengeResultOrderPreview.Compare(second, first), Is.GreaterThan(0));
        }

        [Test]
        public void IdenticalKeys_CompareEqual()
        {
            var first = (1, 1L, TimeSpan.FromTicks(1), "same");
            var second = (1, 1L, TimeSpan.FromTicks(1), "same");
            Assert.That(DailyChallengeResultOrderPreview.Compare(first, second), Is.Zero);
            Assert.That(DailyChallengeResultOrderPreview.Compare(second, first), Is.Zero);
        }

        [Test]
        public void ExtremeNumericValues_PreserveOrder()
        {
            var lowRooms = (int.MinValue, 0L, TimeSpan.Zero, "a");
            var highRooms = (int.MaxValue, 0L, TimeSpan.Zero, "a");
            Assert.That(DailyChallengeResultOrderPreview.Compare(highRooms, lowRooms), Is.LessThan(0));
            Assert.That(DailyChallengeResultOrderPreview.Compare(lowRooms, highRooms), Is.GreaterThan(0));
            var lowPoints = (0, long.MinValue, TimeSpan.Zero, "a");
            var highPoints = (0, long.MaxValue, TimeSpan.Zero, "a");
            Assert.That(DailyChallengeResultOrderPreview.Compare(highPoints, lowPoints), Is.LessThan(0));
            Assert.That(DailyChallengeResultOrderPreview.Compare(lowPoints, highPoints), Is.GreaterThan(0));
            var shortDuration = (0, 0L, TimeSpan.MinValue, "a");
            var longDuration = (0, 0L, TimeSpan.MaxValue, "a");
            Assert.That(DailyChallengeResultOrderPreview.Compare(shortDuration, longDuration), Is.LessThan(0));
            Assert.That(DailyChallengeResultOrderPreview.Compare(longDuration, shortDuration), Is.GreaterThan(0));
        }
    }
}
