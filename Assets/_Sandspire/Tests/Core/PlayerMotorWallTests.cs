using System;
using NUnit.Framework;
using Sandspire.Contracts;
using Sandspire.Foundation;
using Sandspire.Movement.Core;
namespace Sandspire.Tests.Core
{
    public sealed class PlayerMotorWallTests
    {
        [Test]
        public void WallContact_HoldsThenSlidesAtConfiguredSpeed()
        {
            var rig = new Rig();
            rig.Attach();
            float y = rig.Motor.Current.Position.Y;
            for (int i = 0; i < 144; i++) rig.Step();
            Assert.That(rig.Motor.Current.Position.Y, Is.EqualTo(y));
            rig.Step();
            Assert.That(rig.Motor.Current.Velocity.Y, Is.EqualTo(-2));
            Assert.That(rig.Motor.Current.State, Is.EqualTo(MotorSnapshot.Motion.WallContact));
            Assert.That(rig.Dash.Charges, Is.EqualTo(2));
        }
        [Test]
        public void WallContact_DetachesOnContactLossOrLanding()
        {
            var rig = new Rig();
            rig.Attach();
            rig.Wall = false;
            rig.Step();
            Assert.That(rig.Motor.Current.State, Is.EqualTo(MotorSnapshot.Motion.Airborne));
            for (int i = 0; i < 240 && rig.Motor.Current.State != MotorSnapshot.Motion.Grounded; i++) rig.Step();
            Assert.That(rig.Motor.Current.State, Is.EqualTo(MotorSnapshot.Motion.Grounded));
        }
        [Test]
        public void WallRelease_DetachesOnlyWhenDashStarts()
        {
            var rig = new Rig();
            rig.Attach();
            rig.DashAgain(12);
            Assert.That(rig.Motor.Current.State, Is.EqualTo(MotorSnapshot.Motion.Dashing));
            Assert.That(rig.Motor.Segments[0].SampleId.Value, Is.EqualTo(12UL));
        }
        [Test]
        public void HeldWalk_WaitsForGroundedEligibility()
        {
            var rig = new Rig();
            rig.Attach();
            rig.Motor.ApplyWalkIntent(WalkIntent.Left);
            rig.Step();
            Assert.That(rig.Motor.Current.Velocity.X, Is.Zero);
            rig.Wall = false;
            for (int i = 0; i < 240 && rig.Motor.Current.State != MotorSnapshot.Motion.Grounded; i++) rig.Step();
            rig.Step();
            Assert.That(rig.Motor.Current.Velocity.X, Is.LessThan(0));
        }
        [Test]
        public void WallReset_ClearsAttachmentAndPendingWalk()
        {
            var rig = new Rig();
            rig.Attach();
            rig.Motor.ApplyWalkIntent(WalkIntent.Left);
            rig.Motor.ResetTraining(PlayerMotorTests.Attempt("entry"));
            var pair = rig.Motor.RenderSnapshots(0.5);
            Assert.That(pair.Previous.Position, Is.EqualTo(pair.Current.Position));
            rig.Attach();
            rig.Step();
            Assert.That(rig.Motor.Current.Velocity, Is.EqualTo(Vec2.Zero));
        }
        private sealed class Rig : ICollisionWorld, ITrainingResetRequester
        {
            private readonly EntityId _surface = new(PlayerMotorTests.Attempt("entry"), 1);
            private readonly TypedEventBus _bus = new();
            private int _index;
            internal readonly DashModel Dash;
            internal readonly PlayerMotor Motor;
            internal bool Wall = true;
            internal Rig()
            {
                Dash = new DashModel(new DashConfig(12, (0.25, 0.25), (0.1, 0.9), ((2, 2), (1.2, 1))),
                    new EntityId(PlayerMotorTests.Attempt("entry"), 0), _bus);
                var entry = new PlayerMotorResetState(new Vec2(0, 1), Vec2.Zero, default,
                    (new Vec2(-0.5f, 0), new Vec2(0.5f, 1), -0.02f));
                Motor = new PlayerMotor(Dash, this, this, (entry, 30, 2, 0.5f, 4));
                Motor.ApplyWalkConfig(new WalkConfig(4, 32, 48));
            }
            internal void Attach() => DashAgain(11);
            internal void DashAgain(ulong sample)
            {
                Motor.ApplyCommand(SimCommand.AimStart(4096, 0));
                Motor.ApplyCommand(SimCommand.AimRelease(4096, 0).WithSampleId(new InputSampleId(sample)));
                Step();
            }
            internal void Step()
            {
                _bus.BeginStep(PlayerMotorTests.Attempt("entry"), _index++);
                Motor.Step(FixedStepClock.StepSeconds);
                _bus.Flush();
            }
            public void RequestTrainingReset(ITrainingResetRequester.Reason reason) => Assert.Fail("Unexpected fall");
            public CollisionResult Sweep(in CollisionQuery query, Span<CollisionCandidate> candidates)
            {
                var start = query.StartOrigin;
                var delta = query.RequestedDisplacement;
                var end = start + delta;
                CollisionBarrier hit = default;
                if (Wall && delta.X > 0 && start.X < 0.1f && end.X >= 0.1f)
                    hit = new CollisionBarrier(_surface, end, new Vec2(-1, 0), (0.1f - start.X) / delta.X);
                if (start.Y >= 0 && end.Y < 0)
                    hit = new CollisionBarrier(_surface, end, new Vec2(0, 1), -start.Y / delta.Y);
                SupportContact support = default;
                if (Math.Abs(end.Y) < 1e-6f) support = new SupportContact(_surface, new Vec2(0, 1), Vec2.Zero);
                else if (Wall && Math.Abs(end.X - 0.1f) < 1e-6f)
                    support = new SupportContact(_surface, new Vec2(-1, 0), Vec2.Zero);
                return new CollisionResult(hit, support, 0, false);
            }
        }
    }
}
