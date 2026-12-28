using System;
using System.Collections.Generic;
using NUnit.Framework;
using Sandspire.Contracts;
using Sandspire.Foundation;
using Sandspire.Runs;
using Reason = Sandspire.Contracts.ITrainingResetRequester.Reason;
using Kind = Sandspire.Contracts.SimCommandKind;
namespace Sandspire.Tests.Core
{
    public sealed class RoomAttemptLifecycleTests
    {
        private const double Step = FixedStepClock.StepSeconds;
        private static SimCommand Walk => SimCommand.SetWalk(WalkIntent.Right).WithSampleId(new InputSampleId(5));
        private static SimCommand Release => SimCommand.AimRelease(2, 3).WithSampleId(new InputSampleId(7));
        [Test]
        public void Tick_CommitsResetInRegistrationOrderBeforeStep()
        {
            var f = new Fixture();
            var old = f.Run.Attempt;
            f.Bus.Prepare<int>();
            using var flush = f.Bus.Subscribe<int>(0, _ => f.Trace.Add("flush"));
            using var done = f.Bus.Subscribe<TrainingResetCompleted>(0, _ => f.Trace.Add("done"));
            f.Add(() =>
            {
                f.Trace.Add("step");
                if (!f.Run.Attempt.Equals(old)) return;
                f.Host.TrySubmit(SimCommand.Pause());
                f.Host.RequestHitStop(1);
                f.Room.RequestTrainingReset(Reason.Fall);
                f.Bus.Enqueue(TypedEventBus.Partition.Room, 0);
            });
            foreach (var name in new[] { "movement", "aim", "training" })
                f.Room.RegisterResetParticipant(new Participant(attempt =>
                {
                    Assert.That(attempt, Is.EqualTo(f.Run.Attempt).And.Not.EqualTo(old));
                    f.Trace.Add(name);
                }));
            f.Host.Tick(3.5 * Step);
            Assert.That(f.Host.InterpolationFraction, Is.Zero);
            f.Host.Tick(Step);
            Assert.That(f.Trace, Is.EqualTo(new[] {
                "begin0", "step", "flush", "end0", "movement", "aim", "training", "done", "begin0", "step", "end0"
            }));
            Assert.That(f.Rejected, Is.EqualTo(new[] { (0UL, Kind.Pause) }));
        }
        [TestCase(Reason.Fall)]
        [TestCase(Reason.Button)]
        public void Tick_RetriesClearedRoomWithoutAnOldStep(Reason reason)
        {
            var f = new Fixture();
            var old = f.Run.Attempt;
            f.Host.ClearRoom();
            Assert.That(f.Run.Attempt, Is.EqualTo(old));
            int completed = 0;
            using var done = f.Bus.Subscribe<TrainingResetCompleted>(0, _ => completed++);
            f.Room.RequestTrainingReset(reason);
            f.Room.RequestTrainingReset(reason);
            f.Host.Tick(0);
            Assert.That((completed, f.Trace.Count), Is.EqualTo((1, 0)));
            Assert.That(f.Run.Attempt.Room, Is.EqualTo(old.Room));
            Assert.That(f.Run.Attempt.Token, Is.EqualTo("3"));
        }
        [Test]
        public void RoomAttempt_RestoresSeedStreamsAndEntitySequence()
        {
            var f = new Fixture(restore: true);
            ulong seed = DeterministicRng.DeriveRoomSeed(42, 1);
            Assert.Throws<ArgumentException>(() => f.Room.Enter(1, seed ^ 1, "attempt"));
            f.Room.Enter(1, seed, "attempt");
            Assert.That((f.Run.Id.Value, f.Run.Seed, f.Room.Seed), Is.EqualTo(("recorded", 42UL, seed)));
            Assert.That(f.Run.Attempt, Is.EqualTo(new RoomAttemptId(new RoomInstanceId(f.Run.Id, 1), "attempt")));
            var first = f.Room.AllocateEntityId();
            Assert.That(f.Room.AllocateEntityId(), Is.EqualTo(new EntityId(first.Attempt, 1)));
            var draws = Draw(f.Room);
            for (int i = 0; i < draws.Length; i++)
                Assert.That(draws[i], Is.EqualTo(new DeterministicRng(
                    DeterministicRng.DeriveStreamSeed(seed, (RoomRngStream)(i + 1))).NextUInt64()));
            f.Room.RequestTrainingReset(Reason.Button);
            f.Host.Tick(0);
            Assert.That(Draw(f.Room), Is.EqualTo(draws).And.Unique);
            Assert.That(f.Room.AllocateEntityId(), Is.EqualTo(new EntityId(f.Run.Attempt, 0)).And.Not.EqualTo(first));
        }
        [TestCase("pause"), TestCase("exit"), TestCase("restart"), TestCase("end"), TestCase("save"), TestCase("retry")]
        public void Lifecycle_ClearsWalkAndReportsDroppedCommands(string boundary)
        {
            var f = new Fixture();
            bool buffered = false;
            f.Aim = _ => buffered = true;
            f.Room.RegisterResetParticipant(new Participant(_ => buffered = false));
            f.Host.TrySubmit(Walk);
            f.Host.TrySubmit(Release);
            f.Host.Tick(Step);
            f.Host.TrySubmit(Walk);
            f.Host.TrySubmit(Release);
            switch (boundary)
            {
                case "pause": f.Host.TrySubmit(SimCommand.Pause()); f.Host.Tick(0); break;
                case "exit": f.Host.ExitRoom(); break;
                case "restart": f.Host.SetRoomAttempt(new RoomAttemptId(f.Run.Attempt.Room, "replacement")); break;
                case "end": f.Host.EndRun(); break;
                case "save": f.Host.SetDurableSaveWait(true); break;
                case "retry": f.Room.RequestTrainingReset(Reason.Button); f.Host.Tick(0); break;
            }
            Assert.That(f.Intent, Is.EqualTo(WalkIntent.Neutral));
            Assert.That(f.Rejected, Is.EqualTo(new[] { (5UL, Kind.Walk), (7UL, Kind.AimRelease) }));
            if (boundary == "retry") Assert.That(buffered, Is.False);
        }
        [Test]
        public void Commands_ReportHostOutcomesAndDelegateMovement()
        {
            var f = new Fixture();
            var routed = new List<SimCommand>();
            f.Aim = routed.Add;
            var start = SimCommand.AimStart(0, 1).WithSampleId(new InputSampleId(6));
            f.Host.TrySubmit(Walk);
            f.Host.TrySubmit(start);
            for (int i = 0; i < 30; i++) Assert.That(f.Host.TrySubmit(Release), Is.True);
            Assert.That(f.Host.TrySubmit(SimCommand.Recenter()), Is.False);
            Assert.That(f.Overflow, Is.EqualTo(new SimulationCapacityOverflow(3, 32, 33)));
            f.Host.Tick(Step);
            Assert.That(routed[0], Is.EqualTo(start));
            Assert.That(routed.GetRange(1, 30), Is.All.EqualTo(Release));
            f.Host.TrySubmit(SimCommand.Recenter().WithSampleId(new InputSampleId(8)));
            f.Host.Tick(Step);
            f.Host.TrySubmit(SimCommand.Pause().WithSampleId(new InputSampleId(9)));
            f.Host.Tick(0);
            Assert.That(f.Host.TrySubmit(Release), Is.False);
            f.Host.TrySubmit(SimCommand.Resume().WithSampleId(new InputSampleId(10)));
            f.Host.Tick(0);
            Assert.That(f.Applied, Is.EqualTo(new[] {
                (5UL, Kind.Walk), (8UL, Kind.Recenter), (9UL, Kind.Pause), (10UL, Kind.Resume)
            }));
            Assert.That(f.Rejected, Is.EqualTo(new[] { (0UL, Kind.Recenter), (7UL, Kind.AimRelease) }));
        }
        [Test]
        public void Tick_MarksOnlyExecutedSteps()
        {
            var f = new Fixture();
            f.Bus.Prepare<int>();
            using var flush = f.Bus.Subscribe<int>(0, _ => f.Trace.Add("flush"));
            f.Add(() => f.Bus.Enqueue(TypedEventBus.Partition.Room, 0));
            f.Host.TrySubmit(Walk);
            f.Host.Tick(Step / 2);
            Assert.That(f.Trace, Is.Empty);
            f.Host.Tick(Step / 2);
            f.Host.Tick(Step);
            f.Room.RequestTrainingReset(Reason.Button);
            f.Host.Tick(Step);
            Assert.That(f.Trace, Is.EqualTo(new[] {
                "begin0", "Walk", "flush", "end0", "begin1", "flush", "end1", "begin0", "flush", "end0"
            }));
        }
        private static ulong[] Draw(RoomAttemptLifecycle room) => new[] {
            room.Templates.NextUInt64(), room.Enemies.NextUInt64(), room.Skills.NextUInt64(), room.Rewards.NextUInt64()
        };
        private sealed class Participant : ISimulationStepParticipant, ITrainingResetParticipant
        {
            private readonly Action<RoomAttemptId> _action;
            public Participant(Action<RoomAttemptId> action) => _action = action;
            public void ResetTraining(RoomAttemptId attempt) => _action(attempt);
            public void Step(double seconds) => _action(default);
        }
        private sealed class Fixture : IIdGenerator, IMeasurementProbe, ISimulationLog
        {
            public readonly RunManager Run;
            public readonly TypedEventBus Bus = new TypedEventBus();
            public readonly SimulationHost Host;
            public RoomAttemptLifecycle Room => Host.Rooms;
            public readonly List<string> Trace = new List<string>();
            public readonly List<(ulong, Kind)> Applied = new List<(ulong, Kind)>();
            public readonly List<(ulong, Kind)> Rejected = new List<(ulong, Kind)>();
            public Action<SimCommand> Aim = _ => { };
            public WalkIntent Intent;
            public SimulationCapacityOverflow Overflow;
            private (RoomAttemptId, int) _measured;
            private int _token;
            public Fixture(bool restore = false)
            {
                Run = new RunManager(this);
                Run.StartRun(new RunStartRequest(42), restore ? new RunId("recorded") : default);
                var routes = new SimulationHost.CommandRoutes(w => Intent = w, c => Aim(c), () => { }, this);
                Host = new SimulationHost(Run, Bus, this, new(routes, () => Intent = WalkIntent.Neutral));
                if (!restore) Room.Enter(1);
            }
            internal void Add(Action step) =>
                Host.RegisterParticipant(ISimulationStepParticipant.Phase.Movement, new Participant(_ => step()));
            public string NewId() => (++_token).ToString(System.Globalization.CultureInfo.InvariantCulture);
            public void MarkCaptured(InputSampleId id) { }
            public void MarkPresented(InputSampleId id) { }
            public void MarkReplaced(InputSampleId oldId, InputSampleId newId) { }
            public void MarkRejected(InputSampleId id, Kind kind) => Rejected.Add((id.Value, kind));
            public void MarkApplied(InputSampleId id, Kind kind)
            {
                Applied.Add((id.Value, kind));
                Trace.Add(kind.ToString());
            }
            public void MarkStepBegin(RoomAttemptId attempt, int index)
            {
                Assert.That(attempt, Is.EqualTo(Run.Attempt));
                _measured = (attempt, index);
                Trace.Add("begin" + index);
            }
            public void MarkStepEnd(RoomAttemptId attempt, int index)
            {
                Assert.That((attempt, index), Is.EqualTo(_measured));
                Trace.Add("end" + index);
            }
            public void RecordCapacityOverflow(in SimulationCapacityOverflow overflow) => Overflow = overflow;
            public void RecordSimulationOverrun(double seconds) { }
        }
    }
}
