using Sandspire.Foundation;

namespace Sandspire.Contracts
{
    public readonly struct TrainingTargetSnapshot
    {
        public EntityId TargetId { get; }
        public RoomAttemptId Attempt => TargetId.Attempt;
        public Vec2 Position { get; }
        public float Health { get; }
        public bool IsAlive => Health > 0;

        public TrainingTargetSnapshot(EntityId targetId, Vec2 position, float health)
            => (TargetId, Position, Health) = (targetId, position, health);
    }
}
