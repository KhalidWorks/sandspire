using System.Collections.Generic;
using Sandspire.Foundation;

namespace Sandspire.Content
{
    public sealed class EnemyDefinition
    {
        public ContentId Id { get; }
        public (string LocalizationKey, string Faction, ContentId FirstTowerId) Metadata { get; }
        public int BaseSwordHits { get; }
        public IReadOnlyList<BehaviorModule> BehaviorModules { get; }

        public EnemyDefinition(ContentId id,
            (string LocalizationKey, string Faction, ContentId FirstTowerId) metadata,
            int baseSwordHits, BehaviorModule[] behaviorModules)
        {
            Id = id;
            Metadata = metadata;
            BaseSwordHits = baseSwordHits;
            BehaviorModules = ContentSnapshot.Copy(behaviorModules);
        }

        public abstract class BehaviorModule
        {
            private BehaviorModule() { }
            public sealed class Approach : BehaviorModule
            {
                public double TriggerDistance { get; }
                public double Speed { get; }
                public Approach(double triggerDistance, double speed) =>
                    (TriggerDistance, Speed) = (triggerDistance, speed);
            }
            public sealed class MeleeAttack : BehaviorModule
            {
                public double TelegraphDuration { get; }
                public double Range { get; }
                public int Damage { get; }
                public MeleeAttack(double telegraphDuration, double range, int damage) =>
                    (TelegraphDuration, Range, Damage) = (telegraphDuration, range, damage);
            }
            public sealed class RangedAttack : BehaviorModule
            {
                public double TelegraphDuration { get; }
                public double Range { get; }
                public double ProjectileSpeed { get; }
                public int Damage { get; }
                public RangedAttack(double telegraphDuration, double range, double projectileSpeed, int damage) =>
                    (TelegraphDuration, Range, ProjectileSpeed, Damage) =
                        (telegraphDuration, range, projectileSpeed, damage);
            }
            public sealed class DirectionalShield : BehaviorModule
            {
                public string ProtectedSide { get; }
                public IReadOnlyList<string> ExposedSides { get; }
                public IReadOnlyList<string> ExposureTriggers { get; }
                public double ExposureDuration { get; }
                public DirectionalShield(string protectedSide, string[] exposedSides, string[] exposureTriggers,
                    double exposureDuration)
                {
                    (ProtectedSide, ExposureDuration) = (protectedSide, exposureDuration);
                    ExposedSides = ContentSnapshot.Copy(exposedSides);
                    ExposureTriggers = ContentSnapshot.Copy(exposureTriggers);
                }
            }
            public sealed class WeakPoint : BehaviorModule
            {
                public double ExposureDuration { get; }
                public int SwordHits { get; }
                public WeakPoint(double exposureDuration, int swordHits) =>
                    (ExposureDuration, SwordHits) = (exposureDuration, swordHits);
            }
            public sealed class Summon : BehaviorModule
            {
                public ContentId EnemyId { get; }
                public double Interval { get; }
                public int ActiveLimit { get; }
                public Summon(ContentId enemyId, double interval, int activeLimit) =>
                    (EnemyId, Interval, ActiveLimit) = (enemyId, interval, activeLimit);
            }
            public sealed class Revival : BehaviorModule
            {
                public double Duration { get; }
                public int ActiveLimit { get; }
                public int RevivalsPerTarget { get; }
                public Revival(double duration, int activeLimit, int revivalsPerTarget) =>
                    (Duration, ActiveLimit, RevivalsPerTarget) = (duration, activeLimit, revivalsPerTarget);
            }
        }
    }
}
