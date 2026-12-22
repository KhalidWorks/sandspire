namespace Sandspire.Skills
{
    public static class SkillLevelAdvance
    {
        public static bool TryAdvance(int currentLevel, int rarity, out int level, out int resultRarity)
        {
            level = 0;
            resultRarity = 0;
            if (currentLevel < 1 || currentLevel >= 3)
                return false;

            level = currentLevel + 1;
            resultRarity = rarity;
            return true;
        }
    }
}
