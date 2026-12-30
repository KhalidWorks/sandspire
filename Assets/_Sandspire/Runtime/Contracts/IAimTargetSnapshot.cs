using System;
using Sandspire.Foundation;

namespace Sandspire.Contracts
{
    /// <summary>Read-only roster for the current attempt at step start, before aim commands.</summary>
    public interface IAimTargetSnapshot
    {
        public readonly struct AimTarget
        {
            public EntityId Id { get; }
            public Vec2 Position { get; }
            public AimTarget(EntityId id, Vec2 position) => (Id, Position) = (id, position);
        }
        /// <summary>Maximum roster size for this source's lifetime.</summary>
        int Capacity { get; }
        /// <summary>Copies each live, hittable target once with a valid EntityId unique to the attempt roster
        /// and a finite world-space position. Borrows caller storage only for this call, without allocation.
        /// True reports the written prefix length, zero for an empty roster. False sets count to zero for a stale
        /// attempt, unavailable snapshot or insufficient capacity.
        /// Discard all writes on failure.</summary>
        bool TryCopy(RoomAttemptId attempt, Span<AimTarget> destination, out int count);
    }
}
