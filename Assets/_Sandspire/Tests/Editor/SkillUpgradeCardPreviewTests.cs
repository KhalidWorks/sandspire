using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public sealed class SkillUpgradeCardPreviewTests
    {
        [Test]
        public void UnownedSkill_OffersAuthoredLevelOneAsAcquisition()
        {
            var effects = new[] { 0f, 2.5f, 9f, 11f };
            var preview = new SkillUpgradeCardPreview("rare.key", 0, 4, effects);
            Assert.That(preview.RarityKey, Is.EqualTo("rare.key"));
            Assert.That(preview.IsAcquisition, Is.EqualTo(true));
            Assert.That(preview.IsUpgrade, Is.EqualTo(false));
            Assert.That(preview.CurrentLevel, Is.EqualTo(0));
            Assert.That(preview.CurrentEffect.HasValue, Is.EqualTo(false));
            Assert.That(preview.OfferedLevel, Is.EqualTo(1));
            Assert.That(preview.OfferedEffect.HasValue, Is.EqualTo(true));
            Assert.That(preview.OfferedEffect, Is.EqualTo(0f));
            Assert.That(effects, Is.EqualTo(new[] { 0f, 2.5f, 9f, 11f }));
        }

        [Test]
        public void PenultimateSkill_OffersAuthoredFinalLevelAsUpgrade()
        {
            var preview = new SkillUpgradeCardPreview("legendary.key", 3, 4, new[] { 0f, 2.5f, 9f, 11f });
            Assert.That(preview.RarityKey, Is.EqualTo("legendary.key"));
            Assert.That(preview.IsAcquisition, Is.EqualTo(false));
            Assert.That(preview.IsUpgrade, Is.EqualTo(true));
            Assert.That(preview.CurrentLevel, Is.EqualTo(3));
            Assert.That(preview.CurrentEffect, Is.EqualTo(9f));
            Assert.That(preview.OfferedLevel, Is.EqualTo(4));
            Assert.That(preview.OfferedEffect, Is.EqualTo(11f));
        }

        [Test]
        public void MaxedSkill_KeepsCurrentEffectAndOffersNoUpgrade()
        {
            var preview = new SkillUpgradeCardPreview("common.key", 4, 4, new[] { 1f, 2.5f, 9f, 0f });
            Assert.That(preview.RarityKey, Is.EqualTo("common.key"));
            Assert.That(preview.IsAcquisition, Is.EqualTo(false));
            Assert.That(preview.IsUpgrade, Is.EqualTo(false));
            Assert.That(preview.CurrentLevel, Is.EqualTo(4));
            Assert.That(preview.CurrentEffect.HasValue, Is.EqualTo(true));
            Assert.That(preview.CurrentEffect, Is.EqualTo(0f));
            Assert.That(preview.OfferedLevel.HasValue, Is.EqualTo(false));
            Assert.That(preview.OfferedEffect.HasValue, Is.EqualTo(false));
        }
    }
}
