using Sandspire.Foundation;

namespace Sandspire.Contracts
{
    /// <summary>A target impact along the requested path during the current step.</summary>
    public readonly struct CollisionCandidate
    {
        /// <summary>Valid attempt-stable target ID. Use EntityId.CompareTo to break equal-time ties.</summary>
        public EntityId EntityId { get; }
        /// <summary>Target reference position at step start in world units.</summary>
        public Vec2 StartPosition { get; }
        /// <summary>Target translation across the full step in world units.</summary>
        public Vec2 StepDisplacement { get; }
        /// <summary>Normalized impact time in [0, 1], with 0 at step start and 1 at step end.</summary>
        public float TimeOfImpact { get; }

        public CollisionCandidate(EntityId entityId, Vec2 startPosition, Vec2 stepDisplacement, float timeOfImpact)
        {
            EntityId = entityId;
            StartPosition = startPosition;
            StepDisplacement = stepDisplacement;
            TimeOfImpact = timeOfImpact;
        }
    }
}
