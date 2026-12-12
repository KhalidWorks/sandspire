using Sandspire.Foundation;
namespace Sandspire.Contracts
{
    public readonly struct EnemyKilled
    {
        public readonly DashId? DashId;
        public readonly EntityId EnemyId;
        public readonly ContentId EnemyContentId;
        public EnemyKilled(DashId? dashId, EntityId enemyId, ContentId enemyContentId)
            => (DashId, EnemyId, EnemyContentId) = (dashId, enemyId, enemyContentId);
    }
}
