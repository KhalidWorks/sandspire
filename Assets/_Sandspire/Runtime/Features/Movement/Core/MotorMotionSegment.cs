using System;
using Sandspire.Contracts;
using Sandspire.Foundation;

namespace Sandspire.Movement.Core
{
    public readonly struct MotorMotionSegment
    {
        public Vec2 Start { get; }
        public Vec2 End { get; }
        public DashId DashId { get; }
        public InputSampleId SampleId { get; }

        internal MotorMotionSegment(Vec2 start, Vec2 end, DashId dashId, InputSampleId sampleId)
            => (Start, End, DashId, SampleId) = (start, end, dashId, sampleId);
    }

    // Movement exposes swept segments. Target contacts belong to the downstream hit phase.
    // Keep the world's capacity check for both path and endpoint queries.
    internal sealed class MotorGeometryWorld : ICollisionWorld
    {
        private readonly ICollisionWorld _world;
        private readonly CollisionCandidate[] _scratch;

        internal MotorGeometryWorld(ICollisionWorld world, int candidateCapacity)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _scratch = new CollisionCandidate[candidateCapacity];
        }

        public CollisionResult Sweep(in CollisionQuery query, Span<CollisionCandidate> candidates)
        {
            var result = _world.Sweep(query, _scratch);
            bool incomplete = result.InsufficientCandidateCapacity ||
                result.CandidatesWritten < 0 || result.CandidatesWritten > _scratch.Length;
            return new CollisionResult(result.Barrier, result.Support, 0, incomplete);
        }
    }
}
