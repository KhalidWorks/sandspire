using NUnit.Framework;
using Sandspire.Contracts;
using Sandspire.Foundation;
using Sandspire.Runs;
using static Sandspire.Tests.Core.PlayerMotorTests;

namespace Sandspire.Tests.Core
{
    public sealed class PlayerMotorResetTests
    {
        [Test]
        public void Fall_RequestsResetAndRestoresEntryAtBoundary()
        {
            var boundary = new Boundary();
            var rig = new Rig(2, 0, boundary);
            var run = new RunManager(boundary);
            var host = new SimulationHost(run, rig.Bus, boundary, new SimulationHost.CommandRoutes(
                rig.Motor.ApplyWalkIntent, rig.Motor.ApplyCommand, () => { }));
            boundary.Rooms = host.Rooms;
            run.StartRun(new RunStartRequest(1), Attempt("entry").Room.RunId);
            host.Rooms.Enter(1, recordedAttemptToken: "entry");
            host.Rooms.RegisterResetParticipant(rig.Motor);
            host.RegisterParticipant(ISimulationStepParticipant.Phase.Movement, rig.Motor);
            using var completion = rig.Bus.Subscribe<TrainingResetCompleted>(0, _ => boundary.Completions++);
            rig.World.Lip = 0.02f;
            host.TrySubmit(SimCommand.AimStart(4096, 0));
            host.TrySubmit(Release(11));
            host.Tick(Dt);
            Assert.That(rig.Dash.IsDashing, Is.True);
            host.TrySubmit(SimCommand.AimStart(4096, 0));
            host.TrySubmit(SimCommand.SetWalk(WalkIntent.Right));
            for (int i = 0; i < 30 && boundary.Completions == 0; i++) host.Tick(Dt);

            Assert.That(boundary.Falls, Is.EqualTo(1));
            Assert.That(boundary.Completions, Is.EqualTo(1));
            Assert.That(run.Attempt, Is.EqualTo(Attempt("retry")));
            Assert.That(rig.Motor.Support.EntityId, Is.EqualTo(new EntityId(run.Attempt, 1)));
            Assert.That(rig.Dash.IsAiming || rig.Dash.IsDashing, Is.False);
            Assert.That(rig.Dash.Charges, Is.EqualTo(2));
            var pair = rig.Motor.RenderSnapshots(host.InterpolationFraction);
            AssertEntry(pair.Previous);
            AssertEntry(pair.Current);
            host.Tick(Dt);
            AssertEntry(rig.Motor.Current);
        }

        [Test]
        public void Reset_ClearsDashSampleAndRejectsBufferedRelease()
        {
            var probe = new Probe();
            var rig = new Rig(2, 1, probe: probe);
            rig.Step(11);
            rig.Step(12);
            Assert.That(rig.Motor.Current.DashSampleId.Value, Is.EqualTo(11UL));
            Assert.That(rig.Motor.Segments.Length, Is.EqualTo(1));
            rig.Motor.ResetTraining(Attempt("retry"));
            var pair = rig.Motor.RenderSnapshots(0);
            Assert.That(pair.Previous.DashId.IsValid || pair.Previous.DashSampleId.IsValid, Is.False);
            Assert.That(pair.Current.DashId.IsValid || pair.Current.DashSampleId.IsValid, Is.False);
            Assert.That(rig.Motor.Segments.Length, Is.Zero);
            rig.Step();
            rig.Step();
            Assert.That(rig.Dash.IsDashing, Is.False);
            Assert.That(rig.Dash.Charges, Is.EqualTo(2));
            Assert.That(probe.Rejected.Value, Is.EqualTo(12UL));
            Assert.That(probe.Rejections, Is.EqualTo(1));
            Assert.That(probe.AppliedRelease.Value, Is.EqualTo(11UL));
        }

        private static void AssertEntry(MotorSnapshot snapshot)
        {
            Assert.That(snapshot.Position, Is.EqualTo(Vec2.Zero));
            Assert.That(snapshot.Velocity, Is.EqualTo(Vec2.Zero));
            Assert.That(snapshot.State, Is.EqualTo(MotorSnapshot.Motion.Grounded));
            Assert.That(snapshot.DashId.IsValid || snapshot.DashSampleId.IsValid, Is.False);
        }

        private sealed class Boundary : IIdGenerator, ISimulationLog, ITrainingResetRequester
        {
            internal RoomAttemptLifecycle Rooms;
            internal int Falls, Completions;
            public string NewId() => "retry";
            public void RecordCapacityOverflow(in SimulationCapacityOverflow overflow) =>
                Assert.Fail("Capacity overflow");
            public void RecordSimulationOverrun(double discardedSeconds) => Assert.Fail("Simulation overrun");
            public void RequestTrainingReset(ITrainingResetRequester.Reason reason)
            {
                Assert.That(reason, Is.EqualTo(ITrainingResetRequester.Reason.Fall));
                Falls++;
                Rooms.RequestTrainingReset(reason);
            }
        }

        private sealed class Probe : IMeasurementProbe
        {
            internal InputSampleId Rejected, AppliedRelease;
            internal int Rejections;
            public void MarkCaptured(InputSampleId sampleId) { }
            public void MarkApplied(InputSampleId sampleId, SimCommandKind kind)
            {
                if (kind == SimCommandKind.AimRelease) AppliedRelease = sampleId;
            }

            public void MarkRejected(InputSampleId sampleId, SimCommandKind kind)
            {
                Assert.That(kind, Is.EqualTo(SimCommandKind.AimRelease));
                Rejected = sampleId;
                Rejections++;
            }

            public void MarkReplaced(InputSampleId supersededSampleId, InputSampleId replacementSampleId) { }
            public void MarkPresented(InputSampleId sampleId) { }
            public void MarkStepBegin(RoomAttemptId attempt, int stepIndex) { }
            public void MarkStepEnd(RoomAttemptId attempt, int stepIndex) { }
        }
    }
}
