using Sandspire.Foundation;

namespace Sandspire.Contracts
{
    /// <summary>A body sweep in world units for one simulation step.</summary>
    public readonly struct CollisionQuery
    {
        public Vec2 StartOrigin { get; }
        public Vec2 RequestedDisplacement { get; }
        /// <summary>Componentwise minimum of the world-space axis-aligned bounds at the start.</summary>
        public Vec2 BoundsMin { get; }
        /// <summary>Componentwise maximum of the world-space axis-aligned bounds at the start.</summary>
        public Vec2 BoundsMax { get; }

        public CollisionQuery(Vec2 origin, Vec2 stepDisplacement, Vec2 boundsMin, Vec2 boundsMax)
        {
            StartOrigin = origin;
            RequestedDisplacement = stepDisplacement;
            BoundsMin = boundsMin;
            BoundsMax = boundsMax;
        }
    }
}
