using Sandspire.Foundation;
namespace Sandspire.Contracts
{
    public readonly struct PlayerDied
    {
        public readonly EntityId PlayerId;
        public readonly DamageSourceType SourceType;
        public readonly ContentId? SourceContentId;
        public readonly EntityId? SourceEntityId;
        public PlayerDied(EntityId player, DamageSourceType type, ContentId? content, EntityId? entity)
            => (PlayerId, SourceType, SourceContentId, SourceEntityId) = (player, type, content, entity);
    }
}
