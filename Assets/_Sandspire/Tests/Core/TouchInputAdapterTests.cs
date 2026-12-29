using System.Collections.Generic;
using NUnit.Framework;
using Sandspire.Contracts;
using Sandspire.Foundation;
using Sandspire.Gameplay.Unity;
using Sandspire.Runs;
using UnityEngine;
using Kind = Sandspire.Contracts.SimCommandKind;
using Walk = Sandspire.Contracts.WalkIntent;
using Sample = Sandspire.Gameplay.Unity.TouchInputAdapter.TouchSample;
using static Sandspire.Gameplay.Unity.TouchInputAdapter.Phase;
namespace Sandspire.Tests.Core
{
    public sealed class TouchInputAdapterTests
    {
        private const double Step = FixedStepClock.StepSeconds;
        [Test]
        public void SafeArea_ClassifiesWalkAndAimAtBoundaries()
        {
            var f = new Fixture(hold: 0.25);
            f.Frame(At(Down, 99, 50), At(Down, 200, 50), At(Down, 100, 150));
            f.Frame(At(Move, 100, 50, (0, 1)));
            Assert.That(f.Commands, Is.Empty);
            f.Frame(At(Down, 100, 50), At(Move, 101, 50, (0, 0.125)), At(Move, 103, 50), At(Move, 100, 50, (0, 1)));
            Assert.That(f.Commands, Is.Empty);
            f.Input.Sample(0.25);
            f.Frame(At(End, 100, 50), At(Down, 150, 78), At(Move, 149, 78, (0, 0.25)), At(End, 149, 78));
            Assert.That(f.Commands.ConvertAll(c => c.Walk),
                Is.EqualTo(new[] { Walk.Left, Walk.Neutral, Walk.Right, Walk.Neutral }));
            f.Frame(At(Down, 150, 79), At(Move, 156, 79, (0, 1)));
            Assert.That(f.Kinds.GetRange(4, f.Commands.Count - 4), Is.EqualTo(new[] { Kind.AimStart }));
        }
        [TestCase(End), TestCase(Cancel)]
        public void UiDown_IsIsolatedUntilEndOrCancel(TouchInputAdapter.Phase end)
        {
            var f = new Fixture();
            f.Frame(At(Down, 120, 50), At(Move, 130, 50));
            Assert.That((f.Hits, f.Commands.Count), Is.EqualTo((1, 0)));
            f.Frame(At(end, 130, 50), At(Down, 130, 50), At(Down, 160, 50, (2, 0)));
            f.Frame(At(End, 130, 50), At(Move, 170, 50, (2, 0)));
            Assert.That((f.Hits, f.Commands.Count), Is.EqualTo((3, 2)));
            f.Frame(At(end, 170, 50, (2, 0)), At(Down, 160, 50, (2, 0)));
            Assert.That(f.Commands[2].Walk, Is.EqualTo(Walk.Right));
        }
        [Test]
        public void Drag_PromotesWalkWithNeutralBeforeAim()
        {
            var f = new Fixture();
            f.Frame(At(Down, 150, 50), At(End, 156, 50));
            Assert.That(f.Kinds, Is.EqualTo(new[] { Kind.Walk, Kind.Walk, Kind.AimStart, Kind.AimRelease }));
            Assert.That((f.Commands[1].Walk, f.Marks.Count), Is.EqualTo((Walk.Neutral, 2)));
            Assert.That(f.Commands.GetRange(1, 3).ConvertAll(c => c.SampleId), Is.All.EqualTo(f.Marks[1]));
        }
        [Test]
        public void Samples_QuantizeAndTagEveryCommand()
        {
            var f = new Fixture();
            f.Frame(At(Down, 150, 100), At(Move, 1150, -900), At(Move, -850, 1100),
                At(End, 150 + 50f / 4096, 100 - 50f / 4096));
            Assert.That(f.Commands.ConvertAll(c => ((int)c.AimX, (int)c.AimY)),
                Is.EqualTo(new[] { (32767, -32768), (-32768, 32767), (1, -1) }));
            Assert.That(f.Commands.ConvertAll(c => c.SampleId), Is.EqualTo(f.Marks).And.Unique);
            Assert.That(f.Marks, Has.None.EqualTo(default(InputSampleId)));
        }
        [TestCase("touch", false, -1, Kind.AimStart, Kind.AimCancel), TestCase("reset", false, -1, Kind.AimStart)]
        [TestCase("focus", false, 1, Kind.AimCancel), TestCase("layout", false, 1, Kind.AimCancel)]
        [TestCase("focus", true, 2), TestCase("layout", true, 2)]
        public void Cancellation_ClearsHeldStateWithoutRelease(string cause, bool release, int discardedAt,
            params Kind[] expected)
        {
            var f = new Fixture(realHost: true);
            if (release) f.Host.RequestHitStop(2 * Step);
            f.Frame(At(Down, 150, 100), At(release ? End : Move, 156, 100));
            f.Host.Tick(discardedAt == 1 ? 0 : Step);
            Assert.That(f.Rejected, Is.Zero);
            if (cause == "touch") f.Frame(At(Cancel, 160, 100));
            if (cause == "reset") f.Input.ResetTraining(default);
            if (cause == "focus") { f.Input.FocusChanged(false); f.Input.FocusChanged(true); }
            if (cause == "layout") { f.Width++; f.Input.Sample(0); }
            Assert.That(f.DiscardedAt, Is.EqualTo(discardedAt));
            f.Frame(At(End, 160, 100), At(Down, 150, 50));
            f.Host.Tick(2 * Step);
            Assert.That((f.Intent, f.Rejected), Is.EqualTo((Walk.Right, System.Math.Max(0, discardedAt))));
            Assert.That(f.Routed.ConvertAll(r => r.Command.Kind), Is.EqualTo(expected));
        }
        [TestCase("pause"), TestCase("exit"), TestCase("end")]
        public void Lifecycle_ClearsWalkAndRequiresFreshDown(string boundary)
        {
            var f = new Fixture(realHost: true);
            f.Frame(At(Down, 150, 50));
            f.Host.Tick(Step);
            var initialWalk = f.Intent;
            f.Frame(At(Move, 156, 50));
            f.Input.Receive(At(End, 160, 50));
            if (boundary == "pause") { f.Host.TrySubmit(SimCommand.Pause()); f.Host.Tick(0); }
            if (boundary == "exit") f.Host.ExitRoom();
            if (boundary == "end") f.Host.EndRun();
            ((IInputSource)f.Input).Deactivate();
            Assert.That((initialWalk, f.Intent, f.Rejected), Is.EqualTo((Walk.Right, Walk.Neutral, 2)));
            f.Rearm(boundary);
            f.Input.Activate();
            f.Frame(At(Move, 170, 50), At(Down, 110, 50));
            f.Host.Tick(Step);
            Assert.That((f.Intent, f.Routed.Count), Is.EqualTo((Walk.Left, 0)));
        }
        [Test]
        public void Release_PreservesPayloadAndOrderThroughHitStopAndZeroStep()
        {
            var f = new Fixture(realHost: true);
            f.Host.RequestHitStop(2 * Step);
            f.Frame(At(Down, 150, 100), At(Move, 156, 100), At(End, 160, 95));
            f.Host.Tick(2 * Step);
            f.Host.Tick(0);
            Assert.That((f.Routed.Count, f.Rejected), Is.EqualTo((0, 0)));
            f.Host.Tick(2 * Step);
            Assert.That(f.Routed, Is.EqualTo(new[] { (0, 0, SimCommand.AimStart(246, 0).WithSampleId(f.Marks[0])),
                (0, 1, SimCommand.AimRelease(410, -205).WithSampleId(f.Marks[1])) }));
        }
        [Test]
        public void OverflowAndRejection_ClearCaptureWithoutPhantomRelease()
        {
            var f = new Fixture(capacity: 2);
            f.Frame(At(Down, 150, 50));
            for (int i = 0; i < 3; i++) f.Input.Receive(At(End, 160, 50));
            f.Reject = Kind.Walk;
            f.Input.Sample(0);
            Assert.That((f.Input.CapacityFaults, f.Commands.Count, f.Rejected), Is.EqualTo((1, 1, 1)));
            f.Reject = null;
            f.Frame(At(Down, 150, 50));
            f.Reject = Kind.AimStart;
            f.Frame(At(End, 160, 50));
            f.Input.Sample(0);
            Assert.That(f.Kinds, Is.EqualTo(new[] { Kind.Walk, Kind.Walk, Kind.AimCancel,
                Kind.Walk, Kind.Walk, Kind.AimCancel }));
            Assert.That(f.Rejected, Is.EqualTo(2));
        }
        private static Sample At(TouchInputAdapter.Phase phase, float x, float y, (int Id, double Time) p = default) =>
            new(phase, p.Id, new Vector2(x, y), p.Time);
        private sealed class Fixture : IPointerOverUi, IMeasurementProbe, ISimCommandSink
        {
            public readonly TouchInputAdapter Input;
            public readonly SimulationHost Host;
            public readonly List<SimCommand> Commands = new List<SimCommand>();
            public readonly List<InputSampleId> Marks = new List<InputSampleId>();
            public readonly List<(int Step, int Ordinal, SimCommand Command)> Routed = new();
            public List<Kind> Kinds => Commands.ConvertAll(c => c.Kind);
            public Walk Intent { get; private set; }
            public int Hits { get; private set; }
            public int Rejected { get; private set; }
            public Kind? Reject { get; set; }
            public int Width = 150, DiscardedAt = -1;
            private readonly RunManager _run = new RunManager();
            private int _step, _ordinal;
            public Fixture(double hold = 0, bool realHost = false, int capacity = 16)
            {
                var routes = new SimulationHost.CommandRoutes(w => Intent = w,
                    c => Routed.Add((_step, _ordinal++, c)), () => { }, this);
                if (realHost) Host = new(_run, new(), new Log(), new(routes, () => Intent = Walk.Neutral));
                if (Host != null) Rearm("end");
                Input = new TouchInputAdapter(new(0.28f, hold, 0.04f, 0.02f), (this, this, this, () => {
                    DiscardedAt = Commands.Count;
                    Host?.SetDurableSaveWait(true); Host?.SetDurableSaveWait(false);
                }), capacity, () => (new Rect(100, 50, 100, 100), Width));
                Input.Activate();
            }
            public void Rearm(string boundary)
            {
                if (boundary == "end") _run.StartRun(new RunStartRequest(42), new RunId("test"));
                if (boundary != "pause") Host.Rooms.Enter(1, recordedAttemptToken: "attempt");
                else { Host.TrySubmit(SimCommand.Resume()); Host.Tick(0); }
            }
            public void Frame(params Sample[] samples)
            {
                foreach (var sample in samples) Input.Receive(sample);
                Input.Sample(0);
            }
            public bool IsPointerOverUi(Vec2 p) { Hits++; return p.X == 120; }
            public bool TrySubmit(SimCommand c)
            {
                if (c.Kind == Reject) { Rejected++; return false; }
                Commands.Add(c);
                return Host?.TrySubmit(c) ?? true;
            }
            void IMeasurementProbe.MarkCaptured(InputSampleId id) => Marks.Add(id);
            void IMeasurementProbe.MarkRejected(InputSampleId id, Kind kind) => Rejected++;
            void IMeasurementProbe.MarkApplied(InputSampleId id, Kind kind) { }
            void IMeasurementProbe.MarkPresented(InputSampleId id) { }
            void IMeasurementProbe.MarkReplaced(InputSampleId oldId, InputSampleId newId) { }
            void IMeasurementProbe.MarkStepBegin(RoomAttemptId attempt, int index) => (_step, _ordinal) = (index, 0);
            void IMeasurementProbe.MarkStepEnd(RoomAttemptId attempt, int index) { }
        }
        private sealed class Log : ISimulationLog
        {
            public void RecordCapacityOverflow(in SimulationCapacityOverflow overflow) { }
            public void RecordSimulationOverrun(double seconds) { }
        }
    }
}
