using System;
using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public sealed class RoomRecordGapPreviewTests
    {
        [Test]
        public void NoPriorRecord_ReturnsNoGap()
        {
            var result = RoomRecordGapPreview.Evaluate(9, null);
            Assert.That(result.Case, Is.EqualTo("NoPriorRecord"));
            Assert.That(result.RoomsToTie, Is.EqualTo(0));
        }

        [Test]
        public void OneRoomShort_ReturnsOneRoomToTie()
        {
            var result = RoomRecordGapPreview.Evaluate(9, 10);
            Assert.That(result.Case, Is.EqualTo("OneRoomShort"));
            Assert.That(result.RoomsToTie, Is.EqualTo(1));
        }

        [TestCase(8, 2)]
        [TestCase(0, 10)]
        public void BelowRecord_ReturnsExactGap(int currentRoom, int expectedGap)
        {
            var result = RoomRecordGapPreview.Evaluate(currentRoom, 10);
            Assert.That(result.Case, Is.EqualTo("BelowRecord"));
            Assert.That(result.RoomsToTie, Is.EqualTo(expectedGap));
        }

        [Test]
        public void Tie_ReturnsZeroRoomsToTie()
        {
            var result = RoomRecordGapPreview.Evaluate(10, 10);
            Assert.That(result.Case, Is.EqualTo("Tie"));
            Assert.That(result.RoomsToTie, Is.EqualTo(0));
        }

        [Test]
        public void Surpassed_ReturnsZeroRoomsToTie()
        {
            var result = RoomRecordGapPreview.Evaluate(11, 10);
            Assert.That(result.Case, Is.EqualTo("Surpassed"));
            Assert.That(result.RoomsToTie, Is.EqualTo(0));
        }

        [TestCase(-1, null)]
        [TestCase(0, 0)]
        [TestCase(0, -1)]
        public void InvalidRoomOrdinal_IsRejected(int currentRoom, int? priorBestRoom)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => RoomRecordGapPreview.Evaluate(currentRoom, priorBestRoom));
        }
    }
}
