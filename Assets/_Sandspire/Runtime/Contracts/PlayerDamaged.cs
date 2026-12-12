using Sandspire.Foundation;
namespace Sandspire.Contracts {
    public readonly struct PlayerDamaged
    {
        public readonly EntityId PlayerId;
        public readonly DamageSourceType SourceType;
        public readonly ContentId? SourceContentId;
        public readonly EntityId? SourceEntityId;
        public readonly int AppliedDamage, RemainingHealth;
        public PlayerDamaged(EntityId playerId, (DamageSourceType Type, ContentId? ContentId, EntityId? Entity) source,
            int appliedDamage, int remainingHealth)
            => (PlayerId, SourceType, SourceContentId, SourceEntityId, AppliedDamage, RemainingHealth) =
                (playerId, source.Type, source.ContentId, source.Entity, appliedDamage, remainingHealth);
    }
}
