using System;
using Sandspire.Contracts;
using Sandspire.Foundation;

namespace Sandspire.Movement.Core
{
    public sealed class CollisionSweep
    {
        private readonly ICollisionWorld _world;
        private readonly CollisionContactOrder _order = new CollisionContactOrder();

        public CollisionSweep(ICollisionWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        /// <summary>Resolves one step. Only the returned count identifies usable entries in candidates.</summary>
        /// <remarks>
        /// The support probe uses separate caller-owned scratch storage. On failure the result is default
        /// and both buffers are scratch. The caller must discard their contents.
        /// </remarks>
        public bool TrySweep(in CollisionQuery query, CollisionCandidate[] candidates,
            Span<CollisionCandidate> supportScratch, out Result result)
        {
            if (candidates == null) throw new ArgumentNullException(nameof(candidates));
            Span<CollisionCandidate> buffer = candidates;
            if (buffer.Overlaps(supportScratch))
                throw new ArgumentException("Support scratch overlaps candidates.", nameof(supportScratch));

            result = default;
            CollisionResult full = _world.Sweep(query, buffer);
            if (!IsComplete(full, buffer.Length)) return false;

            CollisionBarrier barrier = full.Barrier;
            float limit = barrier.HasHit ? barrier.TimeOfImpact : 1f;
            if (!(limit >= 0f && limit <= 1f)) return false;

            Vec2 displacement = query.RequestedDisplacement * limit;
            SupportContact support = full.Support;
            if (!TryGetSupport(query, displacement, supportScratch, ref support)) return false;

            int count = RetainReachable(buffer.Slice(0, full.CandidatesWritten), limit);
            if (count > 1) Array.Sort(candidates, 0, count, _order);
            result = new Result(displacement, barrier, support, count);
            return true;
        }

        private bool TryGetSupport(in CollisionQuery query, Vec2 displacement, Span<CollisionCandidate> scratch,
            ref SupportContact support)
        {
            Vec2 requested = query.RequestedDisplacement;
            if (requested.X == displacement.X && requested.Y == displacement.Y) return true;

            // Keep the same world step and place the whole body at the reached endpoint.
            var endpoint = new CollisionQuery(query.StartOrigin + displacement, Vec2.Zero,
                query.BoundsMin + displacement, query.BoundsMax + displacement);
            CollisionResult probe = _world.Sweep(endpoint, scratch);
            if (!IsComplete(probe, scratch.Length)) return false;

            support = probe.Support;
            return true;
        }

        private static bool IsComplete(CollisionResult result, int capacity) =>
            !result.InsufficientCandidateCapacity && result.CandidatesWritten >= 0 &&
            result.CandidatesWritten <= capacity;

        private static int RetainReachable(Span<CollisionCandidate> candidates, float limit)
        {
            int count = 0;
            for (int index = 0; index < candidates.Length; index++)
            {
                CollisionCandidate candidate = candidates[index];
                if (candidate.TimeOfImpact <= limit)
                    candidates[count++] = candidate;
            }
            return count;
        }

        public readonly struct Result
        {
            public Vec2 Displacement { get; }
            public CollisionBarrier Barrier { get; }
            public SupportContact Support { get; }
            public int CandidateCount { get; }

            internal Result(Vec2 displacement, CollisionBarrier barrier, SupportContact support, int candidateCount)
            {
                Displacement = displacement;
                Barrier = barrier;
                Support = support.HasSupport ? support : default;
                CandidateCount = candidateCount;
            }
        }
    }
}
