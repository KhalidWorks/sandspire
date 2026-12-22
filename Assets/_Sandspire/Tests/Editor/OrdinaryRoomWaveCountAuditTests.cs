using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public sealed class OrdinaryRoomWaveCountAuditTests
    {
        [Test]
        public void MissingWaveCount_ReportsRoomId()
        {
            var rooms = new (string, int?)[] { ("T01-01", null) };

            Assert.That(OrdinaryRoomWaveCountAudit.Audit(rooms), Is.EqualTo(new[] { "T01-01" }));
        }

        [TestCase(-1, true)]
        [TestCase(0, true)]
        [TestCase(1, false)]
        [TestCase(2, false)]
        [TestCase(3, false)]
        [TestCase(4, true)]
        public void DeclaredWaveCount_ReportsOnlyOutsideInclusiveRange(int count, bool fails)
        {
            var rooms = new (string, int?)[] { ("T01-02", count) };
            var expected = fails ? new[] { "T01-02" } : new string[0];

            Assert.That(OrdinaryRoomWaveCountAudit.Audit(rooms), Is.EqualTo(expected));
        }

        [Test]
        public void MixedWaveCounts_ReportsOnlyFailingRoomIdsInInputOrder()
        {
            var rooms = new (string, int?)[]
            {
                ("T01-04", 0), ("T01-01", 1), ("T01-03", null),
                ("T01-02", 3), ("T01-05", 4)
            };

            Assert.That(OrdinaryRoomWaveCountAudit.Audit(rooms),
                Is.EqualTo(new[] { "T01-04", "T01-03", "T01-05" }));
        }

        [Test]
        public void EmptyRoomList_ReturnsNoRoomIds()
        {
            var rooms = new (string, int?)[0];

            Assert.That(OrdinaryRoomWaveCountAudit.Audit(rooms), Is.Empty);
        }
    }
}
