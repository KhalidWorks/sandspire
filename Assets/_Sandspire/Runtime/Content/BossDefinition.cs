using System.Collections.Generic;
using Sandspire.Foundation;

namespace Sandspire.Content
{
    public sealed class BossDefinition
    {
        public ContentId Id { get; }
        public Identity Metadata { get; }
        public DurabilitySettings Durability { get; }
        public IReadOnlyList<PhaseDefinition> Phases { get; }

        public BossDefinition(ContentId id, Identity metadata, DurabilitySettings durability, PhaseDefinition[] phases)
        {
            Id = id;
            Metadata = metadata;
            Durability = durability;
            Phases = ContentSnapshot.Copy(phases);
        }

        public readonly struct Identity
        {
            public ContentId TowerId { get; }
            public string LocalizationKey { get; }

            public Identity(ContentId towerId, string localizationKey)
            {
                TowerId = towerId;
                LocalizationKey = localizationKey;
            }
        }

        public readonly struct DurabilitySettings
        {
            public int BaseSwordHits { get; }
            public double ExposureSeconds { get; }

            public DurabilitySettings(int baseSwordHits, double exposureSeconds)
            {
                BaseSwordHits = baseSwordHits;
                ExposureSeconds = exposureSeconds;
            }
        }

        public readonly struct PhaseDefinition
        {
            public double StartHealthFraction { get; }
            public IReadOnlyList<AttackPattern> AttackPatterns { get; }

            public PhaseDefinition(double startHealthFraction, AttackPattern[] attackPatterns)
            {
                StartHealthFraction = startHealthFraction;
                AttackPatterns = ContentSnapshot.Copy(attackPatterns);
            }
        }

        public readonly struct AttackPattern
        {
            public string Type { get; }
            public double TelegraphSeconds { get; }
            public double RecoverySeconds { get; }

            public AttackPattern(string type, double telegraphSeconds, double recoverySeconds)
            {
                Type = type;
                TelegraphSeconds = telegraphSeconds;
                RecoverySeconds = recoverySeconds;
            }
        }
    }
}
