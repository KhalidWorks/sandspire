using Sandspire.Foundation;
namespace Sandspire.Contracts
{
    public readonly struct TrainingHitConfirmed
    {
        public readonly RoomAttemptId RoomAttemptId;
        public readonly DashId DashId;
        public readonly EntityId TargetId;
        public readonly float AppliedDamage;
        public TrainingHitConfirmed(RoomAttemptId roomAttemptId, DashId dashId, EntityId targetId, float appliedDamage)
            => (RoomAttemptId, DashId, TargetId, AppliedDamage) = (roomAttemptId, dashId, targetId, appliedDamage);
    }
}
