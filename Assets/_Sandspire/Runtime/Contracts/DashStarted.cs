using Sandspire.Foundation;
namespace Sandspire.Contracts
{
    public readonly struct DashStarted
    {
        public readonly DashId DashId;
        public readonly EntityId PlayerId;
        public DashStarted(DashId dashId, EntityId playerId)
            => (DashId, PlayerId) = (dashId, playerId);
    }
}
