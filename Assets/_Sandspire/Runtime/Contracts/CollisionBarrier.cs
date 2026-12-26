using Sandspire.Foundation;

namespace Sandspire.Contracts
{
    /// <summary>Step blocking contact with world-space point and outward unit normal. Default is a miss.</summary>
    public readonly struct CollisionBarrier
    {
        /// <summary>Attempt-stable geometry ID for a hit.</summary>
        public EntityId EntityId { get; }
        public bool HasHit => EntityId.IsValid;
        public Vec2 Point { get; }
        public Vec2 Normal { get; }
        /// <summary>Impact time in [0, 1] over the requested step, valid when HasHit is true.</summary>
        public float TimeOfImpact { get; }

        public CollisionBarrier(EntityId entityId, Vec2 point, Vec2 normal, float timeOfImpact)
            => (EntityId, Point, Normal, TimeOfImpact) = (entityId, point, normal, timeOfImpact);
    }
}
