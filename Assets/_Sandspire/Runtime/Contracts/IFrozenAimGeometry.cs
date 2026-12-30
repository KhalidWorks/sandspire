using Sandspire.Foundation;

namespace Sandspire.Contracts
{
    /// <summary>Read-only geometry for the current attempt, frozen before aim commands at step start.</summary>
    /// <remarks>
    /// Both queries include moving blockers at their start poses and use execution barrier eligibility.
    /// Report the earliest blocking contact, breaking equal-time ties by ascending EntityId.CompareTo.
    /// TimeOfImpact is normalized to [0, 1] over the full query path. True means complete, with a default
    /// barrier (HasHit is false) for a miss. False means stale attempt or unavailable or incomplete geometry.
    /// Discard the entire output on failure. Queries are allocation-free and ignore target contacts.
    /// </remarks>
    public interface IFrozenAimGeometry
    {
        /// <summary>Queries the full world-space point segment from the player to the aim point.</summary>
        bool TryTraceFrozen(RoomAttemptId attempt, Vec2 start, Vec2 aimPoint, out CollisionBarrier barrier);

        /// <summary>
        /// Sweeps the world-space starting bounds over the entire requested dash displacement.
        /// The bounds translate with the origin along the path.
        /// </summary>
        bool TrySweepFrozen(RoomAttemptId attempt, in CollisionQuery path, out CollisionBarrier barrier);
    }
}
