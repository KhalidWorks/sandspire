using Sandspire.Skills;

namespace Sandspire.Editor
{
    public sealed class SkillLevelAdvancePreview
    {
        public bool IsUpgrade { get; }
        public int? Level { get; }
        public int? Rarity { get; }

        public SkillLevelAdvancePreview(int currentLevel, int rarity)
        {
            IsUpgrade = SkillLevelAdvance.TryAdvance(currentLevel, rarity, out var level, out var resultRarity);
            if (IsUpgrade)
            {
                Level = level;
                Rarity = resultRarity;
            }
        }
    }
}
