using System.Collections.Generic;
using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public sealed class TowerObjectiveAllowlistAuditTests
    {
        [Test]
        public void CrossTowerObjectives_ReportsOnlyDisallowedRoomObjectivePairs()
        {
            var policies = new (string, IReadOnlyList<string>)[]
            {
                ("T01", new[] { "Reach", "Defeat" }), ("T02", new[] { "Protect" })
            };
            var rooms = new (string, string, IReadOnlyList<string>)[]
            {
                ("room-a", "T01", new[] { "Reach", "Protect", "reach", "Protect" }),
                ("room-b", "T02", new[] { "Protect", "Reach", "protect" })
            };

            var result = TowerObjectiveAllowlistAudit.Audit(policies, rooms);

            Assert.That(result.DisallowedObjectives, Is.EqualTo(new[]
            {
                ("room-a", "Protect"), ("room-a", "reach"), ("room-a", "Protect"),
                ("room-b", "Reach"), ("room-b", "protect")
            }));
            Assert.That(result.MissingAllowlists, Is.Empty);
        }

        [Test]
        public void MissingTowerAllowlist_ReportsRoomAndTowerIds()
        {
            var policies = new (string, IReadOnlyList<string>)[] { ("T01", new[] { "Reach" }) };
            var rooms = new (string, string, IReadOnlyList<string>)[]
            {
                ("known", "T01", new[] { "Reach" }),
                ("unknown-a", "t01", new[] { "Reach" }),
                ("unknown-b", "t01", new string[0])
            };

            var result = TowerObjectiveAllowlistAudit.Audit(policies, rooms);

            Assert.That(result.MissingAllowlists, Is.EqualTo(new[] { ("unknown-a", "t01"), ("unknown-b", "t01") }));
            Assert.That(result.DisallowedObjectives, Is.Empty);
        }

        [Test]
        public void EmptyTowerAllowlist_ReportsEveryObjectiveAsDisallowed()
        {
            var policies = new (string, IReadOnlyList<string>)[] { ("T01", new string[0]) };
            var rooms = new (string, string, IReadOnlyList<string>)[]
            {
                ("room-a", "T01", new[] { "Reach", "Defeat" }),
                ("room-b", "T01", new[] { "Reach" })
            };

            var result = TowerObjectiveAllowlistAudit.Audit(policies, rooms);

            Assert.That(result.DisallowedObjectives, Is.EqualTo(new[]
            {
                ("room-a", "Reach"), ("room-a", "Defeat"), ("room-b", "Reach")
            }));
            Assert.That(result.MissingAllowlists, Is.Empty);
        }
    }
}
