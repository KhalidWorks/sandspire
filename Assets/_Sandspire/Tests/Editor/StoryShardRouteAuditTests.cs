using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public sealed class StoryShardRouteAuditTests
    {
        [Test]
        public void RequiredShardOnBothRoutes_IsNotReported()
        {
            var result = StoryShardRouteAudit.FindMissingFromOasis(
                new[] { "story-01" }, new[] { "story-01" }, new[] { "story-01" });

            Assert.That(result, Is.Empty);
        }

        [Test]
        public void RequiredShardOnRiskyRouteOnly_IsReported()
        {
            var result = StoryShardRouteAudit.FindMissingFromOasis(
                new[] { "story-01", "story-02" }, new[] { "story-01" }, new[] { "story-02" });

            Assert.That(result, Is.EqualTo(new[] { "story-02" }));
        }

        [Test]
        public void OptionalCollectibleOnRiskyRouteOnly_IsNotReported()
        {
            var result = StoryShardRouteAudit.FindMissingFromOasis(
                new[] { "story-01" }, new[] { "story-01" }, new[] { "optional-01" });

            Assert.That(result, Is.Empty);
        }

        [Test]
        public void MissingIds_AreDistinctOrdinalAndInputsUnchanged()
        {
            var required = new[] { "b", "A", "a", "b", "missing" };
            var oasis = new[] { "a" };
            var risky = new[] { "b" };

            var result = StoryShardRouteAudit.FindMissingFromOasis(required, oasis, risky);

            Assert.That(result, Is.EqualTo(new[] { "A", "b", "missing" }));
            Assert.That(required, Is.EqualTo(new[] { "b", "A", "a", "b", "missing" }));
            Assert.That(oasis, Is.EqualTo(new[] { "a" }));
            Assert.That(risky, Is.EqualTo(new[] { "b" }));
        }

        [Test]
        public void EmptyCollections_AreAccepted()
        {
            var empty = new string[0];

            Assert.That(StoryShardRouteAudit.FindMissingFromOasis(empty, empty, empty), Is.Empty);
        }
    }
}
