using System;
using NUnit.Framework;
using Sandspire.Contracts;
using Sandspire.Foundation;
using Sandspire.Movement.Core;

namespace Sandspire.Tests.Core
{
    public sealed class PlayerMotorTests
    {
        internal const double Dt = FixedStepClock.StepSeconds;
        internal static RoomAttemptId Attempt(string token) => new(new RoomInstanceId(new RunId("run"), 1), token);
        [Test]
        public void Walk_BrakesAndLosesSupportAtLedge()
        {
            var rig = new Rig(0, 0);
            rig.World.Carry = 0.01f;
            rig.Motor.ApplyCommand(SimCommand.SetWalk(WalkIntent.Right));
            rig.Step();
            float speed = 32f / 120;
            Assert.That(rig.Motor.Current.Velocity.X, Is.EqualTo(speed).Within(1e-6));
            Assert.That(rig.World.RequestedX, Is.EqualTo(0.01f + speed / 120).Within(1e-6));
            Assert.That(rig.Motor.Segments[0].DashId.IsValid, Is.False);
            Assert.That(rig.Dash.Charges, Is.Zero);
            rig.Step();
            rig.Motor.ApplyWalkIntent(WalkIntent.Neutral);
            rig.Step();
            Assert.That(rig.Motor.Current.Velocity.X, Is.EqualTo(2 * speed - 48f / 120).Within(1e-6));
            rig.World.Lip = rig.Motor.Current.Position.X + 0.005f;
            rig.Motor.ApplyWalkIntent(WalkIntent.Right);
            rig.Step();
            float departure = 3 * speed - 48f / 120 + 0.01f * 120 * 0.5f;
            Assert.That(rig.Motor.Support.HasSupport, Is.False);
            Assert.That(rig.Motor.Current.Velocity.X, Is.EqualTo(departure).Within(1e-6));
            rig.Motor.ApplyWalkIntent(WalkIntent.Left);
            rig.Step();
            Assert.That(rig.Motor.Current.Velocity.X, Is.EqualTo(departure).Within(1e-6));
            Assert.That(rig.Motor.Current.Velocity.Y, Is.LessThan(0));
        }
        [Test]
        public void Gravity_CapsFallSpeedAndLandsOnReachableSupport()
        {
            var rig = new Rig(1, 1);
            rig.Step(11);
            rig.Step();
            Assert.That(rig.Motor.Current.Velocity.Y, Is.Zero);
            rig.Step();
            Assert.That(rig.Motor.Current.Velocity.Y, Is.EqualTo(-0.125f).Within(1e-6));
            for (int i = 0; i < 12; i++) rig.Step();
            Assert.That(rig.Motor.Current.Velocity.Y, Is.EqualTo(-2));
            for (int i = 0; i < 100; i++) rig.Step();
            Assert.That(rig.Motor.Current.Position.Y, Is.Zero.Within(1e-6));
            Assert.That(rig.Motor.Current.Velocity.Y, Is.Zero);
            Assert.That(rig.Motor.Current.State, Is.EqualTo(MotorSnapshot.Motion.Grounded));
            Assert.That(rig.Motor.Support.HasSupport, Is.True);
        }
        [Test]
        public void Sweep_PublishesOnlyReachedMotion()
        {
            var rig = new Rig(1, 1);
            rig.World.Wall = 0.05f;
            rig.Step(11);
            var dash = rig.Motor.Segments[0];
            Assert.That(dash.Start.X, Is.Zero);
            Assert.That(dash.End.X, Is.EqualTo(0.05f).Within(1e-6));
            Assert.That(dash.DashId, Is.EqualTo(rig.Motor.Current.DashId));
            Assert.That(dash.SampleId.Value, Is.EqualTo(11UL));
            Assert.That(rig.Motor.Segments[1].Start, Is.EqualTo(dash.End));
            Assert.That(rig.Motor.Segments[1].DashId.IsValid, Is.False);
            var incomplete = new Rig(1, 1);
            incomplete.World.Wall = 0.05f;
            incomplete.World.FailProbe = true;
            incomplete.Step(12);
            Assert.That(incomplete.Motor.Current.Position, Is.EqualTo(new Vec2(0, 1)));
            Assert.That(incomplete.Motor.Segments.Length, Is.Zero);
            Assert.That(incomplete.Motor.Current.DashId.IsValid, Is.False);
            Assert.That(incomplete.Motor.Support.HasSupport, Is.False);
        }
        [Test]
        public void DashSample_PersistsAcrossCompletedSteps()
        {
            var rig = new Rig(1, 1);
            rig.Step(11);
            var id = rig.Motor.Current.DashId;
            for (int i = 1; i <= 3; i++)
            {
                rig.Step();
                var pair = rig.Motor.RenderSnapshots(0.25);
                Assert.That(pair.Previous.Position.X, Is.EqualTo(Math.Min(i, 2.5) * 0.1).Within(1e-6));
                Assert.That(pair.Current.Position.X, Is.EqualTo(Math.Min(i + 1, 2.5) * 0.1).Within(1e-6));
                Assert.That(pair.Previous.DashId, Is.EqualTo(id));
                Assert.That(pair.Previous.DashSampleId.Value, Is.EqualTo(11UL));
                Assert.That(pair.Current.DashSampleId.Value, Is.EqualTo(i < 3 ? 11UL : 0UL));
                Assert.That(pair.Current.DashId, Is.EqualTo(i < 3 ? id : default));
                if (i == 2) Assert.That(rig.Motor.Segments[0].SampleId.Value, Is.EqualTo(11UL));
            }
        }
        internal sealed class Rig
        {
            internal readonly WorldFixture World = new();
            internal readonly TypedEventBus Bus = new();
            internal readonly DashModel Dash;
            internal readonly PlayerMotor Motor;
            private int _index;

            internal Rig(int charges, float y, ITrainingResetRequester reset = null, IMeasurementProbe probe = null)
            {
                Dash = new DashModel(new DashConfig(12, (0.25, 0.25), (0.1, 0.9), ((charges, 2), (1.2, 1))),
                    new EntityId(Attempt("entry"), 0), Bus, probe);
                var entry = new PlayerMotorResetState(new Vec2(0, y), Vec2.Zero, y == 0 ? World.Floor : default,
                    (new Vec2(-0.5f, 0), new Vec2(0.5f, 1), -0.02f));
                Motor = new PlayerMotor(Dash, World, reset ?? World, (entry, 30, 2, 0.5f, 4));
                Motor.ApplyWalkConfig(new WalkConfig(4, 32, 48));
            }

            internal void Step(ulong sample = 0)
            {
                Bus.BeginStep(Attempt("entry"), _index++);
                if (sample != 0)
                { Motor.ApplyCommand(SimCommand.AimStart(4096, 0)); Motor.ApplyCommand(Release(sample)); }
                Motor.Step(Dt);
                Bus.Flush();
            }
        }

        internal static SimCommand Release(ulong sample) =>
            SimCommand.AimRelease(4096, 0).WithSampleId(new InputSampleId(sample));
        internal sealed class WorldFixture : ICollisionWorld, ITrainingResetRequester
        {
            private readonly EntityId _surface = new(Attempt("entry"), 1);
            internal float Lip = float.PositiveInfinity, Wall = float.PositiveInfinity, Carry, RequestedX;
            internal bool FailProbe;
            internal SupportContact Floor => new(_surface, new Vec2(0, 1), new Vec2(Carry, 0));
            public void RequestTrainingReset(ITrainingResetRequester.Reason reason) => Assert.Fail("Unexpected fall");
            public CollisionResult Sweep(in CollisionQuery query, Span<CollisionCandidate> candidates)
            {
                var start = query.StartOrigin;
                var delta = query.RequestedDisplacement;
                var end = start + delta;
                RequestedX = delta.X != 0 ? delta.X : RequestedX;
                CollisionBarrier hit = default;
                if (delta.X > 0 && end.X >= Wall) hit = new(_surface, end, new Vec2(-1, 0), (Wall - start.X) / delta.X);
                if (end.X < Lip && start.Y >= 0 && end.Y < 0)
                    hit = new(_surface, end, new Vec2(0, 1), -start.Y / delta.Y);
                return new CollisionResult(hit, end.X < Lip && Math.Abs(end.Y) < 1e-6f ? Floor : default,
                    0, FailProbe && delta.LengthSquared == 0);
            }
        }
    }
}
