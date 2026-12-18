using System;
using System.Collections.Generic;
using NUnit.Framework;
using Sandspire.Editor;
using Sandspire.Foundation;

namespace Sandspire.Tests.Editor
{
    public sealed class EnemyIntroductionAuditTests
    {
        private static ContentId Id(string value) => new ContentId(value);

        [Test]
        public void RepeatedIds_CountOnlyInFirstRoom()
        {
            var first = new[] { Id("E01"), Id("E01"), Id("E02") };
            IReadOnlyList<ContentId>[] route = { first, new[] { Id("E01"), Id("E03"), Id("E03") }, first };
            var results = EnemyIntroductionAudit.Audit(route);
            Assert.That(results.Length, Is.EqualTo(3));
            Assert.That(results[0].Count, Is.EqualTo(2));
            Assert.That(results[1].Count, Is.EqualTo(1));
            Assert.That(results[2].Count, Is.EqualTo(0));
        }

        [Test]
        public void ReorderedRoute_ReassignsFirstSightings()
        {
            var a = new[] { Id("E01"), Id("E02") };
            var b = new[] { Id("E01") };
            var forward = EnemyIntroductionAudit.Audit(new IReadOnlyList<ContentId>[] { a, b });
            var reverse = EnemyIntroductionAudit.Audit(new IReadOnlyList<ContentId>[] { b, a });
            Assert.That(forward[0].Count, Is.EqualTo(2));
            Assert.That(forward[1].Count, Is.EqualTo(0));
            Assert.That(reverse[0].Count, Is.EqualTo(1));
            Assert.That(reverse[1].Count, Is.EqualTo(1));
        }

        [Test]
        public void RoomCounts_ClassifyInclusiveRange()
        {
            IReadOnlyList<ContentId>[] route = {
                Array.Empty<ContentId>(), new[] { Id("E01") }, new[] { Id("E02"), Id("E03") },
                new[] { Id("E04"), Id("E05"), Id("E06") }
            };
            var results = EnemyIntroductionAudit.Audit(route);
            Assert.That(results.Length, Is.EqualTo(4));
            Assert.That(results[0].Count, Is.EqualTo(0));
            Assert.That(results[0].Classification, Is.EqualTo(EnemyIntroductionAudit.Range.Below));
            Assert.That(results[1].Count, Is.EqualTo(1));
            Assert.That(results[1].Classification, Is.EqualTo(EnemyIntroductionAudit.Range.Within));
            Assert.That(results[2].Count, Is.EqualTo(2));
            Assert.That(results[2].Classification, Is.EqualTo(EnemyIntroductionAudit.Range.Within));
            Assert.That(results[3].Count, Is.EqualTo(3));
            Assert.That(results[3].Classification, Is.EqualTo(EnemyIntroductionAudit.Range.Above));
        }

        [Test]
        public void EmptyRoute_ReturnsNoResults()
        {
            Assert.That(EnemyIntroductionAudit.Audit(Array.Empty<IReadOnlyList<ContentId>>()), Is.Empty);
        }

        [Test]
        public void InvalidInputs_ThrowArgumentExceptions()
        {
            Assert.Throws<ArgumentNullException>(() => EnemyIntroductionAudit.Audit(null));
            Assert.Throws<ArgumentException>(() =>
                EnemyIntroductionAudit.Audit(new IReadOnlyList<ContentId>[] { null }));
            Assert.Throws<ArgumentException>(() =>
                EnemyIntroductionAudit.Audit(new IReadOnlyList<ContentId>[] { new[] { default(ContentId) } }));
        }
    }
}
