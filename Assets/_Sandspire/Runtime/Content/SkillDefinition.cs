using System.Collections.Generic;
using Sandspire.Foundation;

namespace Sandspire.Content
{
    public sealed class SkillDefinition
    {
        public ContentId Id { get; }
        public Identity Metadata { get; }
        public IReadOnlyList<LevelDefinition> Levels { get; }

        public SkillDefinition(ContentId id, Identity metadata, LevelDefinition[] levels)
        {
            Id = id;
            Metadata = metadata;
            Levels = ContentSnapshot.Copy(levels);
        }

        public readonly struct Identity
        {
            public string LocalizationKey { get; }
            public string Family { get; }
            public string Rarity { get; }
            public ContentId FirstTowerId { get; }
            public Identity(string localizationKey, string family, string rarity, ContentId firstTowerId) =>
                (LocalizationKey, Family, Rarity, FirstTowerId) = (localizationKey, family, rarity, firstTowerId);
        }

        public readonly struct LevelDefinition
        {
            public int Level { get; }
            public string EffectType { get; }
            public EffectValues Effects { get; }
            public LevelDefinition(int level, string effectType, EffectValues effects) =>
                (Level, EffectType, Effects) = (level, effectType, effects);
        }

        public readonly struct EffectValues
        {
            public DamageValues Damage { get; }
            public TimingValues Timing { get; }
            public ResourceValues Resources { get; }
            public MarkValues Marks { get; }
            public EffectValues(DamageValues damage, TimingValues timing, ResourceValues resources, MarkValues marks) =>
                (Damage, Timing, Resources, Marks) = (damage, timing, resources, marks);
        }

        public readonly struct DamageValues
        {
            public double? DamageRatio { get; }
            public double? DirectDamageMultiplier { get; }
            public double? Ratio { get; }
            public int? Count { get; }
            public DamageValues(double? damageRatio, double? directDamageMultiplier, double? ratio, int? count) =>
                (DamageRatio, DirectDamageMultiplier, Ratio, Count) =
                    (damageRatio, directDamageMultiplier, ratio, count);
        }

        public readonly struct TimingValues
        {
            public double? DurationSeconds { get; }
            public double? FreezeSeconds { get; }
            public double? DistanceUnits { get; }
            public double? SpeedUnitsPerSecond { get; }
            public TimingValues(double? durationSeconds, double? freezeSeconds, double? distanceUnits,
                double? speedUnitsPerSecond) =>
                (DurationSeconds, FreezeSeconds, DistanceUnits, SpeedUnitsPerSecond) =
                    (durationSeconds, freezeSeconds, distanceUnits, speedUnitsPerSecond);
        }

        public readonly struct ResourceValues
        {
            public int? HeartCount { get; }
            public int? ChargeCount { get; }
            public int? BarrierCount { get; }
            public double? RechargeSeconds { get; }
            public ResourceValues(int? heartCount, int? chargeCount, int? barrierCount, double? rechargeSeconds) =>
                (HeartCount, ChargeCount, BarrierCount, RechargeSeconds) =
                    (heartCount, chargeCount, barrierCount, rechargeSeconds);
        }

        public readonly struct MarkValues
        {
            public int? BurnMarks { get; }
            public int? ChillMarks { get; }
            public int? ElectricMarks { get; }
            public MarkValues(int? burnMarks, int? chillMarks, int? electricMarks) =>
                (BurnMarks, ChillMarks, ElectricMarks) = (burnMarks, chillMarks, electricMarks);
        }
    }
}
