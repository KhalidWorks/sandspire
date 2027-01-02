using System;
using NUnit.Framework;
using Sandspire.Contracts;
using Sandspire.Foundation;
using Sandspire.Movement.Core;
using Motion = Sandspire.Contracts.MotorSnapshot.Motion;
namespace Sandspire.Tests.Core
{
    public sealed class PlayerMotorWallTests
    {
        private const double Dt = FixedStepClock.StepSeconds;
        [Test] public void WallContact_HoldsThenSlidesAtConfiguredSpeed()
        {
            var rig = new Rig(96 * Dt, 0.8, 1); rig.Step(1);
            for (int i = 1; i < 96; i++) rig.Step();
            Assert.That(rig.Motor.Current.State, Is.EqualTo(Motion.WallContact));
            Assert.That(rig.Motor.Current.Position.Y, Is.EqualTo(1));
            Assert.That(rig.Dash.Charges, Is.EqualTo(1));
            rig.Step(); Assert.That(rig.Motor.Current.Position.Y, Is.EqualTo(1 - 3 * Dt / 2).Within(1e-6));
            for (int i = 97; i < 192; i++) rig.Step();
            Assert.That(rig.Dash.Charges, Is.EqualTo(2));
        }
        [TestCase(false)]
        [TestCase(true)] public void WallContact_DetachesOnContactLossOrLanding(bool loseDuringSlide)
        {
            var rig = new Rig(3 * Dt); rig.Step(1); rig.Step(); rig.Step();
            rig.WallTravel = -0.025f; rig.WallBottom = loseDuringSlide ? 1 : -10; rig.Step();
            if (!loseDuringSlide) { rig.Wall = false; rig.Step(); }
            Assert.That(rig.Motor.Current.State, Is.EqualTo(Motion.Airborne));
            Assert.That(rig.Motor.Current.Velocity.X, Is.EqualTo(-1.5f).Within(1e-6));
            rig.Wall = false; rig.Step();
            Assert.That(rig.Motor.Current.Velocity.X, Is.EqualTo(-1.5f).Within(1e-6));
            rig.Wall = true; rig.WallTravel = 0; rig.WallBottom = -10; rig.Step(2);
            float y = rig.Motor.Current.Position.Y; rig.Step(); rig.Step();
            Assert.That(rig.Motor.Current.Position.Y, Is.EqualTo(y));
            rig.Floor = y; rig.Step();
            Assert.That(rig.Motor.Current.State, Is.EqualTo(Motion.Grounded));
        }
        [Test] public void WallRelease_DetachesOnlyWhenDashStarts()
        {
            var rig = new Rig(); rig.Step(1); rig.Step(2, 0);
            Assert.That(rig.Motor.Current.State, Is.EqualTo(Motion.WallContact));
            rig.Step(3, -4096); Assert.That(rig.Dash.Charges, Is.Zero);
            Assert.That(rig.Motor.Current.State, Is.EqualTo(Motion.Dashing));
            var segment = rig.Motor.Segments[0]; Assert.That(segment.End, Is.EqualTo(rig.Motor.Current.Position));
            Assert.That(segment.SampleId.Value, Is.EqualTo(3UL));
            Assert.That(segment.DashId, Is.EqualTo(rig.Motor.Current.DashId));
        }
        [TestCase(false)]
        [TestCase(true)]
        public void HeldWalk_WaitsForGroundedEligibility(bool clear)
        {
            var rig = new Rig(); rig.Step(1);
            rig.Motor.ApplyWalkIntent(WalkIntent.Left); rig.Step();
            Assert.That(rig.Motor.Current.Velocity.X, Is.Zero);
            rig.Step(2, -4096); rig.Motor.ApplyWalkIntent(WalkIntent.Left); rig.Step();
            Assert.That(rig.Motor.Current.Velocity.X, Is.EqualTo(-12));
            rig.Step();
            if (clear) rig.Motor.ApplyWalkIntent(WalkIntent.Neutral);
            rig.Floor = rig.Motor.Current.Position.Y; rig.Step();
            rig.Incomplete = true; rig.Step(); Assert.That(rig.Motor.Segments.Length, Is.Zero);
            rig.Incomplete = false; rig.Step(); Assert.That(rig.Dash.Charges, Is.Zero);
            Assert.That(rig.Motor.Current.Velocity.X, Is.EqualTo(clear ? 0 : -32 * Dt).Within(1e-6));
            rig.Motor.ApplyCommand(SimCommand.AimStart(4096, 0)); rig.Step();
            Assert.That(rig.Motor.Current.Velocity.X, Is.Zero);
        }
        [Test] public void WallReset_ClearsAttachmentAndPendingWalk()
        {
            var rig = new Rig(3 * Dt); rig.Step(1); rig.Step(); rig.Step();
            rig.Motor.ApplyWalkIntent(WalkIntent.Left); rig.Motor.ResetTraining(PlayerMotorTests.Attempt("entry"));
            var snapshots = rig.Motor.RenderSnapshots(0.5);
            Assert.That(snapshots.Previous, Is.EqualTo(snapshots.Current));
            rig.Step(2); rig.Step(); rig.Step();
            Assert.That(rig.Motor.Current.Position.Y, Is.EqualTo(1));
            rig.Floor = 1; rig.Step();
            Assert.That(rig.Motor.Current.Velocity.X, Is.Zero);
        }
        private sealed class Rig : ICollisionWorld, ITrainingResetRequester
        {
            private readonly TypedEventBus _bus = new();
            private readonly EntityId _wall = new(PlayerMotorTests.Attempt("entry"), 1), _floor =
                new(PlayerMotorTests.Attempt("entry"), 2);
            private int _step;
            internal readonly DashModel Dash;
            internal readonly PlayerMotor Motor;
            internal bool Wall = true, Incomplete;
            internal float Floor = -10, WallBottom = -10, WallTravel;
            internal Rig(double hold = 1, double recharge = 1.2, int charges = 2)
            {
                Dash = new(new DashConfig(12, (0.25, 0.25), (0.1, 0.9), ((charges, 2), (recharge, 1))),
                    new EntityId(_wall.Attempt, 0), _bus);
                Motor = new(Dash, this, this, (new PlayerMotorResetState(new Vec2(0, 1), Vec2.Zero,
                    default, (new Vec2(-0.5f, 0), new Vec2(0.5f, 1), -20)), 30, 2, 0.5f, 0, (hold, 3)));
                Motor.ApplyWalkConfig(new WalkConfig(4, 32, 48));
            }
            internal void Step(ulong sample = 0, short x = 4096)
            {
                _bus.BeginStep(_wall.Attempt, _step++);
                if (sample != 0) { Motor.ApplyCommand(SimCommand.AimStart(x, 0)); Motor.ApplyCommand(
                    SimCommand.AimRelease(x, 0).WithSampleId(new InputSampleId(sample))); }
                Motor.Step(Dt); _bus.Flush();
            }
            public void RequestTrainingReset(ITrainingResetRequester.Reason reason) => Assert.Fail("Unexpected reset");
            public CollisionResult Sweep(in CollisionQuery query, Span<CollisionCandidate> candidates)
            {
                var (start, motion) = (query.StartOrigin, query.RequestedDisplacement);
                var end = start + motion;
                var side = new Vec2(-1, 0); var up = new Vec2(0, 1);
                float wallTime = ImpactTime(start.X, motion.X, Wall ? 0.05f : float.PositiveInfinity);
                float floorTime = ImpactTime(-start.Y, -motion.Y, -Floor);
                CollisionBarrier hit = floorTime <= 1 && floorTime <= wallTime ? new(_floor, end, up, floorTime) :
                    wallTime <= 1 ? new(_wall, end, side, wallTime) : default;
                if (Math.Abs(end.Y - Floor) < 1e-6f) return new(hit, new(_floor, up, Vec2.Zero), 0, Incomplete);
                float wallX = motion.LengthSquared == 0 ? 0.05f : 0.05f + WallTravel;
                var support = Wall && end.Y >= WallBottom && Math.Abs(end.X - wallX) < 1e-6f ?
                    new SupportContact(_wall, side, new Vec2(WallTravel, 0)) : default;
                return new(hit, support, 0, Incomplete);
            }
            private static float ImpactTime(float start, float delta, float boundary) =>
                delta > 0 && start + delta >= boundary ? (boundary - start) / delta : 2;
        }
    }
}
