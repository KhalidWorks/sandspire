using NUnit.Framework;
using Sandspire.Editor;
using Sandspire.Foundation;
using RoomFact = Sandspire.Editor.ThermalMasteryQualificationPreview.RoomFact;

namespace Sandspire.Tests.Editor
{
    public sealed class ThermalMasteryQualificationPreviewTests
    {
        private static RoomFact Fact(int index, bool completed = true, bool thermal = true, int damage = 0)
        {
            return new RoomFact(new RoomInstanceId(new RunId("attempt"), index), completed, thermal, damage);
        }

        [TestCase(2, false)]
        [TestCase(3, true)]
        [TestCase(4, true)]
        public void QualifyingRoomCount_RequiresAtLeastThree(int count, bool eligible)
        {
            var rooms = new RoomFact[count];
            for (int i = 0; i < count; i++) rooms[i] = Fact(i + 1);
            var result = ThermalMasteryQualificationPreview.Evaluate(rooms, true, false);
            Assert.That(result.count, Is.EqualTo(count));
            Assert.That(result.eligible, Is.EqualTo(eligible));
        }

        [Test]
        public void RoomFacts_ExcludeIncompleteNonThermalAndDamagedRooms()
        {
            var rooms = new[] { Fact(1), Fact(2, completed: false), Fact(3, thermal: false), Fact(4, damage: 1) };
            var result = ThermalMasteryQualificationPreview.Evaluate(rooms, true, false);
            Assert.That(result.count, Is.EqualTo(1));
            Assert.That(result.eligible, Is.EqualTo(false));
        }

        [Test]
        public void RepeatedRoomFacts_CountEachVisitOnce()
        {
            var rooms = new[] { Fact(1), Fact(2), Fact(1) };
            var result = ThermalMasteryQualificationPreview.Evaluate(rooms, true, false);
            Assert.That(result.count, Is.EqualTo(2));
            Assert.That(result.eligible, Is.EqualTo(false));
        }

        [Test]
        public void TowerWithoutWin_DoesNotQualify()
        {
            var result = ThermalMasteryQualificationPreview.Evaluate(new[] { Fact(1), Fact(2), Fact(3) }, false, false);
            Assert.That(result.count, Is.EqualTo(3));
            Assert.That(result.eligible, Is.EqualTo(false));
        }

        [Test]
        public void RewardedRevive_VetoesMastery()
        {
            var result = ThermalMasteryQualificationPreview.Evaluate(new[] { Fact(1), Fact(2), Fact(3) }, true, true);
            Assert.That(result.count, Is.EqualTo(3));
            Assert.That(result.eligible, Is.EqualTo(false));
        }
    }
}
