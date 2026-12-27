using Sandspire.Foundation;

namespace Sandspire.Contracts
{
    public readonly struct AimPreviewSnapshot
    {
        public bool IsVisible { get; }
        public Vec2 TrajectoryStart { get; }
        public Vec2 TrajectoryEnd { get; }
        public Vec2 Landing { get; }
        public CollisionBarrier FirstCollision { get; }
        // Copy the applied aim ID even when hidden by cancellation.
        public InputSampleId AppliedAimSampleId { get; }

        public AimPreviewSnapshot(bool isVisible, (Vec2 Start, Vec2 End, Vec2 Landing) trajectory,
            CollisionBarrier firstCollision, InputSampleId appliedAimSampleId)
        {
            (TrajectoryStart, TrajectoryEnd, Landing) = trajectory;
            (IsVisible, FirstCollision, AppliedAimSampleId) = (isVisible, firstCollision, appliedAimSampleId);
        }
    }
}
