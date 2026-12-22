using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public sealed class SkillLevelAdvancePreviewTests
    {
        [TestCase(1, 2)]
        [TestCase(2, 3)]
        public void RepeatPick_AdvancesToNextLevel(int currentLevel, int expectedLevel)
        {
            var preview = new SkillLevelAdvancePreview(currentLevel, 7);
            Assert.That(preview.IsUpgrade, Is.EqualTo(true));
            Assert.That(preview.Level, Is.EqualTo(expectedLevel));
        }

        [Test]
        public void CappedLevel_RejectsUpgrade()
        {
            var preview = new SkillLevelAdvancePreview(3, 7);
            Assert.That(preview.IsUpgrade, Is.EqualTo(false));
            Assert.That(preview.Level.HasValue, Is.EqualTo(false));
            Assert.That(preview.Rarity.HasValue, Is.EqualTo(false));
        }

        [TestCase(-1)]
        [TestCase(0)]
        [TestCase(4)]
        public void InvalidLevel_RejectsUpgrade(int currentLevel)
        {
            var preview = new SkillLevelAdvancePreview(currentLevel, 7);
            Assert.That(preview.IsUpgrade, Is.EqualTo(false));
            Assert.That(preview.Level.HasValue, Is.EqualTo(false));
            Assert.That(preview.Rarity.HasValue, Is.EqualTo(false));
        }

        [TestCase(1, -7)]
        [TestCase(1, 42)]
        [TestCase(2, -7)]
        [TestCase(2, 42)]
        public void ValidUpgrade_PreservesSuppliedRarity(int currentLevel, int rarity)
        {
            var preview = new SkillLevelAdvancePreview(currentLevel, rarity);
            Assert.That(preview.IsUpgrade, Is.EqualTo(true));
            Assert.That(preview.Rarity, Is.EqualTo(rarity));
        }
    }
}
