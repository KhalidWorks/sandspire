using System;
using NUnit.Framework;
using Sandspire.Contracts;
using Sandspire.Foundation;
using Sandspire.Movement.Core;

namespace Sandspire.Movement.Tests
{
    public sealed class CollisionSweepTests
    {
        [Test]
        public void Sweep_ClipsAtFirstBarrier()
        {
            var world = new StepWorld { WallX = 5f };
            world.Targets = new[] { Target(1, 8f), Target(2, 4f), Target(3, 2f) };
            var buffer = new CollisionCandidate[4];
            buffer[3] = Target(9, 0f);

            Assert.That(new CollisionSweep(world).TrySweep(Query(0f, 10f), buffer, Span<CollisionCandidate>.Empty,
                out var step), Is.True);
            Assert.That(step.Displacement.X, Is.EqualTo(4f));
            Assert.That(step.Barrier.EntityId, Is.EqualTo(Id(80)));
            Assert.That(step.Barrier.TimeOfImpact, Is.EqualTo(0.4f));
            Assert.That(step.CandidateCount, Is.EqualTo(2));
            Assert.That(buffer[0].EntityId, Is.EqualTo(Id(3)));
            Assert.That(buffer[1].EntityId, Is.EqualTo(Id(2)));
            Assert.That(buffer[1].TimeOfImpact, Is.EqualTo(0.4f));
            Assert.That(buffer[3].EntityId, Is.EqualTo(Id(9)));
        }

        [Test]
        public void Sweep_OrdersMovingContactsByTimeThenId()
        {
            var world = new StepWorld();
            var sweep = new CollisionSweep(world);
            var buffer = new CollisionCandidate[3];
            CollisionCandidate late = Target(1, 7f);
            CollisionCandidate moving = Target(9, 8f, -6f);
            CollisionCandidate tied = Target(2, 5f);
            var permutations = new[] { new[] { late, moving, tied }, new[] { moving, tied, late } };

            foreach (var targets in permutations)
            {
                world.Targets = targets;
                Assert.That(sweep.TrySweep(Query(0f, 10f), buffer, Span<CollisionCandidate>.Empty, out var step),
                    Is.True);
                Assert.That(step.Displacement.X, Is.EqualTo(10f));
                Assert.That(step.CandidateCount, Is.EqualTo(3));
                Assert.That(buffer[0].EntityId, Is.EqualTo(Id(2)));
                Assert.That(buffer[1].EntityId, Is.EqualTo(Id(9)));
                Assert.That(buffer[1].TimeOfImpact, Is.EqualTo(0.5f));
                Assert.That(buffer[1].StartPosition.X, Is.EqualTo(8f));
                Assert.That(buffer[1].StepDisplacement.X, Is.EqualTo(-6f));
                Assert.That(buffer[2].EntityId, Is.EqualTo(Id(1)));
            }
        }

        [Test]
        public void Sweep_ReturnsReachableSlopeAndPlatformMotion()
        {
            var world = new StepWorld { WallX = 5f, LipX = 5f, Targets = new[] { Target(1, 2f) } };
            var buffer = new CollisionCandidate[1];
            var scratch = new CollisionCandidate[1];

            Assert.That(new CollisionSweep(world).TrySweep(Query(0f, 10f), buffer, scratch, out var step), Is.True);
            Assert.That(world.ProbeCount, Is.EqualTo(1));
            Assert.That(world.Probe.StartOrigin.X, Is.EqualTo(4f));
            Assert.That(world.Probe.BoundsMin.X, Is.EqualTo(3f));
            Assert.That(world.Probe.BoundsMax.X, Is.EqualTo(5f));
            Assert.That(step.Displacement.X, Is.EqualTo(4f));
            Assert.That(step.Support.HasSupport, Is.True);
            Assert.That(step.Support.EntityId, Is.EqualTo(Id(81)));
            Assert.That(step.Support.Normal.X, Is.EqualTo(-0.6f));
            Assert.That(step.Support.Normal.Y, Is.EqualTo(0.8f));
            Assert.That(step.Support.StepDisplacement.X, Is.EqualTo(0.25f));
            Assert.That(step.Support.StepDisplacement.Y, Is.EqualTo(0.125f));
            Assert.That(step.CandidateCount, Is.EqualTo(1));
            Assert.That(buffer[0].EntityId, Is.EqualTo(Id(1)));
            Assert.That(buffer[0].TimeOfImpact, Is.EqualTo(0.2f));
        }

        [Test]
        public void Sweep_ClearsSupportPastLip()
        {
            var world = new StepWorld { LipX = 2f };
            var sweep = new CollisionSweep(world);
            var buffer = Array.Empty<CollisionCandidate>();
            Assert.That(sweep.TrySweep(Query(0f, 1f), buffer, Span<CollisionCandidate>.Empty, out var supported),
                Is.True);
            Assert.That(supported.Support.HasSupport, Is.True);

            Assert.That(sweep.TrySweep(Query(1f, 3f), buffer, Span<CollisionCandidate>.Empty, out var departed),
                Is.True);
            Assert.That(departed.Support.HasSupport, Is.False);
            Assert.That(departed.Displacement.X, Is.EqualTo(3f));
            Assert.That(world.ProbeCount, Is.Zero);
        }

        [Test]
        public void Sweep_RejectsIncompleteResults()
        {
            VerifyIncomplete(new StepWorld { Targets = new[] { Target(1, 2f), Target(2, 3f) } }, false);
            VerifyIncomplete(new StepWorld { FullCount = -1 }, false);
            VerifyIncomplete(new StepWorld { FullCount = 2 }, false);
            VerifyIncomplete(new StepWorld { WallX = 5f, ProbeCountOverride = -1 }, true);
            VerifyIncomplete(new StepWorld { WallX = 5f, ProbeCountOverride = 2 }, true);
            VerifyIncomplete(new StepWorld { WallX = 5f, ProbeCapacityFailure = true }, true);
        }

        private static void VerifyIncomplete(StepWorld world, bool expectProbe)
        {
            world.LipX = 20f;
            var sweep = new CollisionSweep(world);
            var buffer = new CollisionCandidate[1];
            var scratch = new CollisionCandidate[1];

            Assert.That(sweep.TrySweep(Query(0f, 10f), buffer, scratch, out var step), Is.False);
            Assert.That(world.ProbeCount, Is.EqualTo(expectProbe ? 1 : 0));
            Assert.That(step.Displacement.X, Is.Zero);
            Assert.That(step.Displacement.Y, Is.Zero);
            Assert.That(step.Barrier.HasHit, Is.False);
            Assert.That(step.Support.HasSupport, Is.False);
            Assert.That(step.CandidateCount, Is.Zero);
        }

        private static CollisionQuery Query(float origin, float displacement) =>
            new CollisionQuery(new Vec2(origin, 0f), new Vec2(displacement, 0f),
                new Vec2(origin - 1f, 0f), new Vec2(origin + 1f, 2f));

        private static EntityId Id(int sequence) =>
            new EntityId(new RoomAttemptId(new RoomInstanceId(new RunId("sweep"), 1), "attempt"), sequence);

        private static CollisionCandidate Target(int sequence, float x, float motion = 0f) =>
            new CollisionCandidate(Id(sequence), new Vec2(x, 0f), new Vec2(motion, 0f), 0f);

        private sealed class StepWorld : ICollisionWorld
        {
            public CollisionCandidate[] Targets = Array.Empty<CollisionCandidate>();
            public float WallX = float.PositiveInfinity;
            public float LipX = float.NegativeInfinity;
            public int? FullCount;
            public int? ProbeCountOverride;
            public bool ProbeCapacityFailure;
            public int ProbeCount;
            public CollisionQuery Probe;

            public CollisionResult Sweep(in CollisionQuery query, Span<CollisionCandidate> candidates)
            {
                float travel = query.RequestedDisplacement.X;
                var support = SupportAt(query.StartOrigin.X + travel);
                if (travel == 0f) return ProbeEndpoint(query, candidates, support);

                var barrier = FindBarrier(query, travel);
                int count = 0;
                foreach (var target in Targets)
                {
                    float time = (target.StartPosition.X - query.StartOrigin.X) / (travel - target.StepDisplacement.X);
                    if (time < 0f || time > 1f) continue;
                    if (count == candidates.Length) return new CollisionResult(barrier, support, count, true);
                    candidates[count++] = new CollisionCandidate(target.EntityId, target.StartPosition,
                        target.StepDisplacement, time);
                }

                return new CollisionResult(barrier, support, FullCount ?? count, false);
            }

            private CollisionResult ProbeEndpoint(in CollisionQuery query, Span<CollisionCandidate> candidates,
                SupportContact support)
            {
                Probe = query;
                ProbeCount++;
                int count = candidates.IsEmpty ? 0 : 1;
                if (count > 0) candidates[0] = Target(99, query.StartOrigin.X);
                return new CollisionResult(default, support, ProbeCountOverride ?? count, ProbeCapacityFailure);
            }

            private CollisionBarrier FindBarrier(in CollisionQuery query, float travel)
            {
                float time = (WallX - query.BoundsMax.X) / travel;
                return time >= 0f && time <= 1f
                    ? new CollisionBarrier(Id(80), new Vec2(WallX, 0f), new Vec2(-1f, 0f), time)
                    : default;
            }

            private SupportContact SupportAt(float endpoint) => endpoint <= LipX
                ? new SupportContact(Id(81), new Vec2(-0.6f, 0.8f), new Vec2(0.25f, 0.125f))
                : default;
        }
    }
}
