using System;
using NUnit.Framework;
using Sandspire.Content;
using Sandspire.Foundation;
namespace Sandspire.Tests.Core
{
    public sealed class ContentCatalogTests
    {
        [Test]
        public void TryGet_UsesExactIdAndConstructionSnapshot()
        {
            var levels = Array.Empty<SkillDefinition.LevelDefinition>();
            var first = new SkillDefinition(new ContentId("L01"), default, levels);
            var second = new SkillDefinition(new ContentId("L02"), default, levels);
            var entries = new[] { second, first };
            var catalog = new ContentCatalog<SkillDefinition>(entries, entry => entry.Id);
            entries[1] = null;
            Assert.That(catalog.TryGet(new ContentId("L01"), out var found), Is.True);
            Assert.That(found, Is.SameAs(first));
            Assert.That(catalog.TryGet(new ContentId("L010"), out var missing), Is.False);
            Assert.That(missing, Is.Null);
            Assert.That(catalog.TryGet(default, out var invalid), Is.False);
            Assert.That(invalid, Is.Null);
        }
        [TestCase((string)null), TestCase("L02")]
        public void Constructor_RejectsInvalidOrDuplicateIds(string secondId) =>
            Assert.Throws<ArgumentException>(() => new ContentCatalog<ContentId>(
                new[] { new ContentId("L02"), secondId == null ? default : new ContentId(secondId) }, id => id));
    }
}
