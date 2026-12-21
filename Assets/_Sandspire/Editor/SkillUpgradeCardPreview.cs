using System;
using System.Collections.Generic;

namespace Sandspire.Editor
{
    public sealed class SkillUpgradeCardPreview
    {
        public string RarityKey { get; }
        public int CurrentLevel { get; }
        public float? CurrentEffect { get; }
        public int? OfferedLevel { get; }
        public float? OfferedEffect { get; }
        public bool IsAcquisition => CurrentLevel == 0;
        public bool IsUpgrade => CurrentLevel > 0 && OfferedLevel.HasValue;

        public SkillUpgradeCardPreview(
            string rarityKey, int currentLevel, int maximumLevel, IReadOnlyList<float> effectsByLevel)
        {
            if (rarityKey == null) throw new ArgumentNullException(nameof(rarityKey));
            if (effectsByLevel == null) throw new ArgumentNullException(nameof(effectsByLevel));
            if (maximumLevel < 1) throw new ArgumentOutOfRangeException(nameof(maximumLevel));
            if (currentLevel < 0 || currentLevel > maximumLevel)
                throw new ArgumentOutOfRangeException(nameof(currentLevel));
            if (effectsByLevel.Count < maximumLevel)
                throw new ArgumentException("An effect is required for each level.", nameof(effectsByLevel));

            RarityKey = rarityKey;
            CurrentLevel = currentLevel;
            CurrentEffect = currentLevel == 0 ? (float?)null : effectsByLevel[currentLevel - 1];
            if (currentLevel < maximumLevel)
            {
                OfferedLevel = currentLevel + 1;
                OfferedEffect = effectsByLevel[currentLevel];
            }
        }
    }
}
