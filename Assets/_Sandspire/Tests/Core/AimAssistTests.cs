using System;
using NUnit.Framework;
using Sandspire.Contracts;
using Sandspire.Foundation;
using Sandspire.Movement.Core;
using Sandspire.Movement.Tests;
using AimTarget = Sandspire.Contracts.IAimTargetSnapshot.AimTarget;

namespace Sandspire.Tests.Core
{
    public sealed class AimAssistTests
    {
        [TestCase("inclusive", 1), TestCase("nearest", -1), TestCase("tie", -1)]
        [TestCase("roster", 0), TestCase("trace", 0)]
        public void Preview_SelectsEligibleTarget(string scenario, int expected)
        {
            var rig = SelectionRig(scenario);
            rig.Start(); rig.Step();
            Assert.That(rig.Preview.IsVisible && Math.Sign(rig.Preview.Landing.Y) == expected, Is.True);
            if (scenario == "tie") Array.Reverse(rig.Roster);
            if (scenario == "roster") (rig.Roster, rig.Query.RosterComplete) = (Array.Empty<AimTarget>(), true);
            if (scenario == "nearest") rig.Roster = new[] { rig.Roster[1] };
            rig.Step();
            Assert.That(Math.Sign(rig.Preview.Landing.Y), Is.EqualTo(scenario == "nearest" ? 0 : expected));
        }
        private static Rig SelectionRig(string scenario)
        {
            var rig = new Rig(angle: scenario == "inclusive" ? 90 : 10);
            rig.Roster = scenario switch
            {
                "inclusive" => new[] { rig.Target(1, 0, 7) },
                "nearest" => new[] { rig.Target(1, 2, -.2f), rig.Target(2, 8, .25f), rig.Target(3, 4, .2f),
                    rig.Target(4, 3, -.2f) },
                "tie" => new[] { rig.Target(2, 3, .25f), rig.Target(1, 3, -.25f) },
                "trace" => new[] { rig.Target(1, 3, .25f), rig.Target(2, 4, -.25f) },
                _ => rig.Roster
            };
            rig.WallBeforeX = scenario == "nearest" ? 2 : -1;
            rig.Query.RosterComplete = scenario != "roster";
            rig.TraceFailsAtX = scenario == "trace" ? 4 : -1;
            return rig;
        }
        [TestCase("same step"), TestCase("prior step"), TestCase("switch"), TestCase("new attempt")]
        public void Release_RequiresContinuousPublication(string scenario)
        {
            var rig = new Rig(scenario is "switch" or "new attempt" ? 2 : 1);
            rig.Start(); rig.Command(SimCommand.AimUpdate(410, 0), 2);
            if (scenario != "same step") rig.Step();
            if (scenario == "switch") rig.Roster = new[] { rig.Target(2, 3, .25f) };
            if (scenario == "new attempt")
            {
                rig.Command(SimCommand.AimCancel(), 3); rig.Reset(); rig.Start();
            }
            if (scenario is "switch" or "new attempt") rig.Step();
            rig.Release(); Assert.That(rig.Dash.DashVelocity.Y > 0, Is.EqualTo(scenario == "prior step"));
            Assert.That(rig.Preview.IsVisible, Is.False);
            Assert.That(rig.Preview.AppliedAimSampleId.Value, Is.EqualTo(4UL));
        }
        [TestCase(true), TestCase(false)]
        public void Release_RevalidatesPriorIdOnly(bool removed)
        {
            var rig = new Rig();
            rig.Start(); rig.Step();
            var alternate = rig.Target(2, 4, -.25f);
            rig.Roster = removed ? new[] { alternate } : new[] { alternate, rig.Roster[0] };
            rig.WallBeforeX = removed ? 0 : 3;
            rig.Release(); Assert.That(rig.Dash.DashVelocity.Y, Is.Zero);
        }
        [TestCase(true), TestCase(false)]
        public void Preview_UsesFullFrozenBodySweep(bool complete)
        {
            var rig = new Rig();
            (rig.Query.FrozenBlock, rig.Query.SweepComplete) = (true, complete); rig.Start(); rig.Step();
            Assert.That(rig.LastSweep.RequestedDisplacement.Length, Is.GreaterThan(1));
            Assert.That(rig.LastSweep.BoundsMin.X, Is.EqualTo(-.5f));
            Assert.That(rig.Preview.IsVisible, Is.EqualTo(complete));
            Assert.That(rig.Preview.FirstCollision.HasHit, Is.EqualTo(complete));
            Assert.That(rig.Preview.Landing.Length, Is.EqualTo(complete ? 1 : 0).Within(1e-6));
            (rig.Query.FrozenBlock, rig.Query.SweepComplete) = (false, true); rig.Step();
            Assert.That(rig.Preview.IsVisible && !rig.Preview.FirstCollision.HasHit, Is.True);
            Assert.That(rig.Preview.Landing, Is.EqualTo(rig.LastSweep.RequestedDisplacement));
        }
        [Test]
        public void BufferedRelease_PreservesResolvedSwipe()
        {
            var rig = new Rig();
            float distance = Buffer(rig); rig.Step();
            var segment = rig.Motor.Segments[0];
            Assert.That(segment.End.Y, Is.GreaterThan(segment.Start.Y));
            Assert.That(rig.Dash.AppliedDashSampleId.Value, Is.EqualTo(4UL));
            float total = (segment.End - segment.Start).Length;
            while (rig.Dash.IsDashing) total += rig.Dash.TakeDashMotion(out _).Length;
            Assert.That(total, Is.EqualTo(distance).Within(1e-5));
            rig = new Rig();
            Buffer(rig); rig.Query.LiveBlock = true; rig.Step();
            Assert.That(rig.Dash.IsDashing, Is.False);
            segment = rig.Motor.Segments[0];
            Assert.That((segment.End - segment.Start).Length, Is.InRange(.108f, .109f));
        }
        private static float Buffer(Rig rig)
        {
            rig.Start(); rig.Release(); rig.Start(); rig.Step(); rig.Release();
            rig.Roster = new[] { rig.Target(1, 3, -.25f) }; rig.Query.FrozenBlock = true;
            rig.Step();
            rig.Dash.StopDash();
            return rig.LastSweep.RequestedDisplacement.Length;
        }
        [Test]
        public void Preview_CarriesAppliedSampleThroughCancel()
        {
            var rig = new Rig();
            rig.Start(); rig.Step();
            Assert.That(rig.Preview.IsVisible && rig.Preview.AppliedAimSampleId.Value == 1, Is.True);
            rig.Command(SimCommand.AimUpdate(450, 0), 2); rig.Step();
            Assert.That(rig.Preview.IsVisible && rig.Preview.AppliedAimSampleId.Value == 2, Is.True);
            rig.Command(SimCommand.AimCancel(), 3); rig.Step();
            Assert.That(!rig.Preview.IsVisible && rig.Preview.AppliedAimSampleId.Value == 3, Is.True);
            rig.Reset(); Assert.That(rig.Preview, Is.EqualTo(default(AimPreviewSnapshot)));
        }
        private sealed class Rig : IAimTargetSnapshot, IFrozenAimGeometry, ICollisionWorld
        {
            private RoomAttemptId _attempt = DashLifecycleTests.Attempt;
            private readonly TypedEventBus _events = new TypedEventBus();
            private int _step;
            internal readonly DashModel Dash;
            internal readonly PlayerMotor Motor;
            private readonly AimAssist _assist;
            internal AimTarget[] Roster;
            internal float WallBeforeX = -1, TraceFailsAtX = -1;
            internal CollisionQuery LastSweep;
            internal (bool RosterComplete, bool SweepComplete, bool FrozenBlock, bool LiveBlock) Query =
                (true, true, false, false);
            internal AimPreviewSnapshot Preview => _assist.Preview;
            public int Capacity => 4;
            internal Rig(int dwell = 1, double angle = 10)
            {
                Roster = new[] { Target(1, 3, .25f) };
                Dash = new DashModel(DashLifecycleTests.Config(), new EntityId(_attempt, 0), _events);
                _assist = new AimAssist(this, this, (angle, 7, dwell));
                var entry = new PlayerMotorResetState(default, default, default,
                    (new Vec2(-.5f, -.5f), new Vec2(.5f, .5f), -10));
                Motor = new PlayerMotor((Dash, _assist), this,
                    new PlayerMotorTests.WorldFixture(), (entry, 0, 16, 0, 0, (1, 2)));
                _events.BeginStep(_attempt, _step++);
            }
            internal AimTarget Target(int id, float x, float y) => new AimTarget(new EntityId(_attempt, id), new(x, y));
            internal void Command(SimCommand command, ulong sample) =>
                Motor.ApplyCommand(command.WithSampleId(new InputSampleId(sample)));
            internal void Start() => Command(SimCommand.AimStart(400, 0), 1);
            internal void Release() => Command(SimCommand.AimRelease(400, 0), 4);
            internal void Step() { Motor.Step(FixedStepClock.StepSeconds); Next(); }
            internal void Reset()
            {
                _attempt = new RoomAttemptId(_attempt.Room, "b");
                Motor.ResetTraining(_attempt); Next();
                Roster = new[] { Target(1, 3, .25f) };
            }
            private void Next() { _events.Flush(); _events.BeginStep(_attempt, _step++); }
            public bool TryCopy(RoomAttemptId attempt, Span<AimTarget> destination, out int count)
            {
                Roster.AsSpan().CopyTo(destination); count = Roster.Length;
                return Query.RosterComplete && attempt.Equals(_attempt);
            }
            public bool TryTraceFrozen(RoomAttemptId attempt, Vec2 start, Vec2 end, out CollisionBarrier barrier)
            {
                barrier = end.X <= WallBeforeX || end.X == TraceFailsAtX ? Block(.5f) : default;
                return end.X != TraceFailsAtX && attempt.Equals(_attempt);
            }
            public bool TrySweepFrozen(RoomAttemptId attempt, in CollisionQuery path, out CollisionBarrier barrier)
            {
                LastSweep = path;
                barrier = Query.FrozenBlock ? Block(1 / path.RequestedDisplacement.Length) : default;
                return Query.SweepComplete && attempt.Equals(_attempt);
            }
            public CollisionResult Sweep(in CollisionQuery query, Span<CollisionCandidate> candidates) =>
                new CollisionResult(Query.LiveBlock && query.RequestedDisplacement.X > 0 ? Block(.5f) : default,
                    default, 0, false);
            private CollisionBarrier Block(float fraction) =>
                new CollisionBarrier(new EntityId(_attempt, 9), new Vec2(1, 0), new Vec2(-1, 0), fraction);
        }
    }
}
