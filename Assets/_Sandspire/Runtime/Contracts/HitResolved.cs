using Sandspire.Foundation;
namespace Sandspire.Contracts
{
    public readonly struct HitResolved
    {
        public readonly DashId? DashId;
        public readonly EntityId TargetId;
        public readonly float AppliedDamage;
        public HitResolved(DashId? dashId, EntityId targetId, float appliedDamage)
            => (DashId, TargetId, AppliedDamage) = (dashId, targetId, appliedDamage);
    }
}
