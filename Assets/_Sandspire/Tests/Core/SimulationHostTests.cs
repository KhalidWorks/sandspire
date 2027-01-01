using System;
using System.Collections.Generic;
using NUnit.Framework;
using Sandspire.Contracts;
using Sandspire.Foundation;
using Sandspire.Runs;
using Sandspire.Movement.Core;
using Unity.PerformanceTesting;
using Phase = Sandspire.Contracts.ISimulationStepParticipant.Phase;
namespace Sandspire.Tests.Core
{
    public sealed class SimulationHostTests
    {
        private const double Step = FixedStepClock.StepSeconds;
        private static RoomAttemptId Attempt(string token) => new(new RoomInstanceId(new RunId("run"), 1), token);
        [Test]
        public void Tick_ExecutesParticipantsAndFlushInOrder()
        {
            var order = new List<int>();
            var f = new Fixture(walk: _ => order.Add(1));
            var attempt = Attempt("restart");
            f.Host.SetRoomAttempt(attempt, 17);
            f.Add(Phase.TrainingHits, _ => { order.Add(4); f.Bus.Enqueue(TypedEventBus.Partition.Combat, 6); });
            f.Add(Phase.Movement, dt => { Assert.That(dt, Is.EqualTo(Step)); order.Add(2); });
            f.Add(Phase.TrainingHits, _ => order.Add(5));
            f.Add(Phase.Movement, _ => order.Add(3));
            EventId dispatchedId = default;
            using var sub = f.Bus.SubscribeQueued<int>(0, (id, n) => { dispatchedId = id; order.Add(n); });
            Assert.That(f.Host.TrySubmit(SimCommand.SetWalk(WalkIntent.Left)), Is.True);
            f.Host.Tick(Step);
            Assert.That(dispatchedId, Is.EqualTo(new EventId(attempt, 17, 0)));
            Assert.That(order, Is.EqualTo(new[] { 1, 2, 3, 4, 5, 6 }));
        }
        [Test]
        public void Tick_PreservesWalkAndAimOrderAcrossStoppedFrames()
        {
            var actual = new List<SimCommand>();
            var f = new Fixture(w => actual.Add(SimCommand.SetWalk(w)), actual.Add);
            var commands = new[] {
                SimCommand.SetWalk(WalkIntent.Right), SimCommand.SetWalk(WalkIntent.Neutral),
                SimCommand.AimStart(17, -3), SimCommand.AimUpdate(-4, 5), SimCommand.AimCancel(),
                SimCommand.AimStart(-7, 9), SimCommand.AimRelease(short.MinValue, short.MaxValue)
            };
            f.Host.RequestHitStop(0.0625);
            foreach (var command in commands)
                Assert.That(f.Host.TrySubmit(command), Is.True);
            f.Host.Tick(0.0625 + Step / 4);
            Assert.That(actual, Is.Empty);
            f.Host.Tick(Step);
            Assert.That(actual, Is.EqualTo(commands));
        }
        [Test]
        public void TrySubmit_RejectsOverflowAndClearsAtLifecycleBoundaries()
        {
            var actual = new List<WalkIntent>();
            var f = new Fixture(actual.Add);
            var left = SimCommand.SetWalk(WalkIntent.Left);
            const int accepted = 32;
            for (int i = 0; i < accepted; i++)
                Assert.That(f.Host.TrySubmit(left), Is.True);
            Assert.That(f.Host.TrySubmit(SimCommand.SetWalk(WalkIntent.Right)), Is.False);
            Assert.That(f.Overflow, Is.EqualTo(new SimulationCapacityOverflow(3, accepted, accepted + 1)));
            f.Host.Tick(Step);
            Assert.That(actual, Has.Count.EqualTo(accepted).And.All.EqualTo(WalkIntent.Left));
            actual.Clear();
            f.Host.TrySubmit(left);
            f.Host.ExitRoom();
            Assert.That(f.Host.TrySubmit(left), Is.False);
            f.Host.SetRoomAttempt(Attempt("entry"));
            f.Host.Tick(Step);
            f.Host.TrySubmit(left);
            f.Host.SetRoomAttempt(Attempt("restart"));
            f.Host.Tick(Step);
            f.Host.TrySubmit(left);
            f.Host.SetDurableSaveWait(true);
            Assert.That(f.Host.TrySubmit(left), Is.False);
            f.Host.SetDurableSaveWait(false);
            f.Host.Tick(Step);
            f.Host.TrySubmit(left);
            f.Host.EndRun();
            f.Host.SetRoomAttempt(Attempt("next-run"));
            f.Host.Tick(Step);
            Assert.That(actual, Is.Empty);
        }
        [Test]
        public void Tick_UsesInjectedTimeAndReportsOverrun()
        {
            var f = new Fixture();
            f.Host.Tick(Step / 2);
            Assert.That(f.Steps, Is.Zero);
            Assert.That(f.Host.InterpolationFraction, Is.EqualTo(0.5));
            f.Host.Tick(Step / 2);
            f.Host.Tick(1.0 / 60);
            f.Host.Tick(0.1);
            Assert.That(f.Steps, Is.EqualTo(9));
            Assert.That(f.Overrun, Is.EqualTo(0.05).Within(1e-12));
        }
        [Test]
        public void Tick_PreservesPendingStepsThroughHitStop()
        {
            var f = new Fixture();
            int flushed = 0;
            using var subscription = f.Bus.SubscribeQueued<int>(0, (_, payload) => flushed += payload);
            f.Add(Phase.TrainingHits, _ =>
            {
                f.Bus.Enqueue(TypedEventBus.Partition.Combat, 1);
                if (f.Steps is not (1 or 2)) return;
                f.Host.RequestHitStop(0.25);
                f.Host.RequestHitStop(0.125);
            });
            f.Host.Tick(Step / 2);
            f.Host.Tick(0.05);
            Assert.That(flushed, Is.EqualTo(1));
            f.Host.Tick(0.125);
            Assert.That(f.Steps, Is.EqualTo(1));
            f.Host.Tick(0.15625); // 125 ms of stop and 31.25 ms of fresh time.
            Assert.That(flushed, Is.EqualTo(2));
            Assert.That(f.Overrun, Is.EqualTo(0.03125));
            f.Host.Tick(0.28125); // The new 250 ms stop preserves the four remaining steps.
            Assert.That(flushed, Is.EqualTo(8));
            Assert.That(f.Overrun, Is.EqualTo(0.03125 + 2 * Step).Within(1e-12));
            Assert.That(f.Host.InterpolationFraction, Is.EqualTo(0.25).Within(1e-12));
        }
        [Test]
        public void Tick_DrainsExternalEventsBeforeCheckingRunState()
        {
            var f = new Fixture();
            f.Bus.Prepare<int>();
            using var subscription = f.Bus.Subscribe<int>(0, value => f.Host.SetDurableSaveWait(value == 1));
            f.Bus.EnqueueOutOfStep(1);
            f.Host.Tick(6 * Step);
            Assert.That(f.Steps, Is.Zero);
            f.Bus.EnqueueOutOfStep(0);
            f.Add(Phase.TrainingHits, _ => f.Host.EndRun());
            f.Host.Tick(6 * Step);
            Assert.That(f.Steps, Is.EqualTo(1));
            f.Bus.EnqueueOutOfStep(1);
            f.Host.Tick(0);
            Assert.That(f.Run.IsWaitingForDurableSave, Is.True);
        }
        [Test]
        public void Tick_PauseFreezesTimeAndAllowsResume()
        {
            var f = new Fixture(aim: _ => Assert.Fail("Pause must clear queued aim input."));
            f.Host.Tick(Step / 2);
            f.Host.RequestHitStop(0.125);
            Assert.That(f.Host.TrySubmit(SimCommand.AimRelease(4, 8)), Is.True);
            f.Host.TrySubmit(SimCommand.Pause());
            f.Host.Tick(1);
            Assert.That(((IRunPauseView)f.Run).IsPaused, Is.True);
            Assert.That(f.Host.TrySubmit(SimCommand.AimRelease(4, 8)), Is.False);
            f.Host.TrySubmit(SimCommand.Resume());
            f.Host.Tick(0);
            Assert.That(((IRunPauseView)f.Run).IsPaused, Is.False);
            f.Host.Tick(0.125);
            Assert.That(f.Steps, Is.Zero);
            Assert.That(f.Host.InterpolationFraction, Is.EqualTo(0.5));
            f.Host.Tick(Step / 2);
            Assert.That(f.Steps, Is.EqualTo(1));
        }
        [Test, Performance]
        public void Tick_SteadyStepAllocatesZeroBytes()
        {
            var f = new Fixture();
            f.Add(Phase.TrainingHits, _ => f.Bus.Enqueue(TypedEventBus.Partition.Combat, 1));
            using var subscription = f.Bus.SubscribeQueued<int>(0, (_, _) => { });
            void Work()
            {
                f.Host.TrySubmit(SimCommand.SetWalk(WalkIntent.Neutral));
                f.Host.TrySubmit(SimCommand.AimStart(1, 2));
                f.Host.TrySubmit(SimCommand.AimUpdate(3, 4));
                f.Host.TrySubmit(SimCommand.AimCancel());
                f.Host.TrySubmit(SimCommand.AimRelease(-1, -2));
                f.Host.TrySubmit(SimCommand.Recenter());
                f.Host.Tick(Step);
            }
            Work();
            long before = GC.GetAllocatedBytesForCurrentThread();
            Work();
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
            Measure.Method(Work).WarmupCount(1).MeasurementCount(5).IterationsPerMeasurement(1).GC().Run();
        }
        [Test]
        public void Tick_ConvertsOnlyAdmittedTime()
        {
            var policy = new RecordingPolicy();
            var f = new Fixture(policy, null, false);
            f.Host.Tick(0.1);
            Assert.That(policy.Values, Is.EqualTo(new[] { 0.05 }).Within(1e-12));
            f.Host.RequestHitStop(0.08);
            f.Host.Tick(0.04);
            Assert.That(policy.Values.Count, Is.EqualTo(1));
            f.Host.Tick(0.07);
            Assert.That(policy.Values[1], Is.EqualTo(0.03).Within(1e-12));
            f.Host.TrySubmit(SimCommand.Pause());
            f.Host.Tick(1);
            Assert.That(policy.Values.Count, Is.EqualTo(2));
            Assert.That((f.Steps + f.Host.InterpolationFraction) * Step, Is.EqualTo(0.04).Within(1e-12));
        }
        [Test]
        public void TrainingReset_RestoresFullAimBudgetAndKeepsScale()
        {
            var dash = new DashModel(new DashConfig(26, (1.5, 6.5), (0.04, 0.35), ((2, 2), (1.2, 1))),
                new EntityId(Attempt("initial"), 0), new TypedEventBus());
            var policy = new AimSlowdownPolicy(dash, 0.35, 2, (1, 3));
            var f = new Fixture(policy, c => dash.ApplyAimCommand(c), true);
            f.Host.Rooms.RegisterResetParticipant(policy);
            dash.ApplyAimCommand(SimCommand.AimStart(400, 0));
            for (int i = 0; i < 40; i++) f.Host.Tick(0.05);
            var old = f.Run.Attempt;
            f.Host.Rooms.RequestTrainingReset(ITrainingResetRequester.Reason.Button);
            f.Host.Tick(0);
            Assert.That(f.Run.Attempt, Is.Not.EqualTo(old));
            dash.ResetTraining(f.Run.Attempt);
            dash.ApplyAimCommand(SimCommand.AimStart(400, 0));
            double before = f.Steps + f.Host.InterpolationFraction;
            f.Host.Tick(0.05);
            Assert.That((f.Steps + f.Host.InterpolationFraction - before) * Step,
                Is.EqualTo(0.0175).Within(1e-12));
            for (int i = 0; i < 39; i++) f.Host.Tick(0.05);
            before = f.Steps + f.Host.InterpolationFraction;
            f.Host.Tick(0.05);
            Assert.That((f.Steps + f.Host.InterpolationFraction - before) * Step,
                Is.EqualTo(0.05).Within(1e-12));
        }
        private sealed class RecordingPolicy : IAimTimePolicy
        {
            public readonly List<double> Values = new List<double>();
            public double ConvertAdmittedSeconds(double seconds) { Values.Add(seconds); return seconds / 2; }
        }
        private sealed class Fixture : ISimulationLog, IIdGenerator
        {
            public readonly RunManager Run = new RunManager();
            public readonly TypedEventBus Bus = new TypedEventBus();
            public readonly SimulationHost Host;
            public int Steps;
            public double Overrun;
            public SimulationCapacityOverflow Overflow;
            public Fixture(Action<WalkIntent> walk = null, Action<SimCommand> aim = null)
            {
                Host = new SimulationHost(Run, Bus, this, new SimulationHost.CommandRoutes(
                    walk ?? (static _ => { }), aim ?? (static _ => { }), static () => { }));
                Host.SetRoomAttempt(Attempt("initial"));
                Add(Phase.Movement, _ => Steps++);
            }
            public Fixture(IAimTimePolicy policy, Action<SimCommand> aim, bool room)
            {
                Run = new RunManager(this);
                var routes = new SimulationHost.CommandRoutes(static _ => { }, aim ?? (static _ => { }),
                    static () => { });
                Host = new SimulationHost(Run, Bus, this, new SimulationHost.CommandRoutes(routes, policy));
                if (room)
                {
                    Run.StartRun(new RunStartRequest(42), new RunId("run"));
                    Host.Rooms.Enter(1, recordedAttemptToken: "initial");
                }
                else Host.SetRoomAttempt(Attempt("initial"));
                Add(Phase.Movement, _ => Steps++);
            }
            public string NewId() => "retry";
            public void Add(Phase phase, Action<double> step) => Host.RegisterParticipant(phase, new Participant(step));
            public void RecordCapacityOverflow(in SimulationCapacityOverflow overflow) => Overflow = overflow;
            public void RecordSimulationOverrun(double discardedSeconds) => Overrun += discardedSeconds;
        }
        private sealed class Participant : ISimulationStepParticipant
        {
            private readonly Action<double> _step;
            public Participant(Action<double> step) => _step = step;
            public void Step(double stepSeconds) => _step(stepSeconds);
        }
    }
}
