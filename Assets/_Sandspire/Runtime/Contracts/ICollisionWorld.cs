using System;

namespace Sandspire.Contracts
{
    /// <summary>Collision snapshot for the current 120 Hz simulation step.</summary>
    public interface ICollisionWorld
    {
        /// <summary>Queries the full requested path and reports blocking and target contacts separately.</summary>
        /// <param name="query">World-space body and motion for this step.</param>
        /// <param name="candidates">Caller-owned storage borrowed only until this call returns.</param>
        /// <returns>
        /// Contact data and the span prefix count. Discard on capacity failure.</returns>
        CollisionResult Sweep(in CollisionQuery query, Span<CollisionCandidate> candidates);
    }
}
