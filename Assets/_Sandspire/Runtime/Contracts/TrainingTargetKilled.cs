using Sandspire.Foundation;
namespace Sandspire.Contracts
{
    public readonly struct TrainingTargetKilled
    {
        public readonly RoomAttemptId RoomAttemptId;
        public readonly DashId DashId;
        public readonly EntityId TargetId;
        public TrainingTargetKilled(RoomAttemptId roomAttemptId, DashId dashId, EntityId targetId)
            => (RoomAttemptId, DashId, TargetId) = (roomAttemptId, dashId, targetId);
    }
}
