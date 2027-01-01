using System;
using Sandspire.Contracts;
using Sandspire.Foundation;

namespace Sandspire.Runs
{
    public sealed class SimulationHost : IHitStopRequester, ISimCommandSink
    {
        private readonly FixedStepClock _clock;
        private readonly RunManager _run;
        private readonly TypedEventBus _bus;
        private readonly SimulationCommandQueue _commands;
        private readonly SimulationParticipants _participants = new SimulationParticipants();
        private readonly Func<bool> _canStep;
        private readonly Action _executeStep;
        private int _stepIndex;
        private bool _stepping;
        private readonly IMeasurementProbe _probe;

        public RoomAttemptLifecycle Rooms { get; }

        public readonly struct CommandRoutes
        {
            internal readonly Action<WalkIntent> Walk;
            internal readonly Action<SimCommand> Aim;
            internal readonly Action Recenter;
            internal readonly IMeasurementProbe Probe;
            internal readonly Action ClearWalk;
            internal readonly IAimTimePolicy AimTimePolicy;

            public CommandRoutes(Action<WalkIntent> walk, Action<SimCommand> aim, Action recenter,
                IMeasurementProbe probe = null)
            {
                Walk = walk ?? throw new ArgumentNullException(nameof(walk));
                Aim = aim ?? throw new ArgumentNullException(nameof(aim));
                Recenter = recenter ?? throw new ArgumentNullException(nameof(recenter));
                Probe = probe;
                ClearWalk = null;
                AimTimePolicy = null;
            }

            // Lifecycle cleanup is separate from dispatching submitted walk commands.
            public CommandRoutes(CommandRoutes routes, Action clearWalk)
                : this(routes.Walk, routes.Aim, routes.Recenter, routes.Probe) =>
                (ClearWalk, AimTimePolicy) = (clearWalk ?? throw new ArgumentNullException(nameof(clearWalk)),
                    routes.AimTimePolicy);

            public CommandRoutes(CommandRoutes routes, IAimTimePolicy policy)
                : this(routes.Walk, routes.Aim, routes.Recenter, routes.Probe) =>
                (ClearWalk, AimTimePolicy) = (routes.ClearWalk, policy);

            internal bool IsValid => Walk != null && Aim != null && Recenter != null;
        }

        public SimulationHost(RunManager run, TypedEventBus bus, ISimulationLog log, CommandRoutes routes)
        {
            _run = run ?? throw new ArgumentNullException(nameof(run));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            if (!routes.IsValid) throw new ArgumentException("Command routes are required.", nameof(routes));
            _clock = new FixedStepClock(log, convertAdmittedSeconds:
                routes.AimTimePolicy == null ? null : routes.AimTimePolicy.ConvertAdmittedSeconds);
            _probe = routes.Probe;
            _commands = new SimulationCommandQueue(log, routes);
            Rooms = new RoomAttemptLifecycle(run, this);
            _bus.Prepare<TrainingResetCompleted>();
            _canStep = CanStep;
            _executeStep = ExecuteStep;
        }

        public double InterpolationFraction => _clock.InterpolationFraction;

        public void Tick(double elapsedSeconds)
        {
            RequireOutsideStep();
            _bus.DrainOutOfStep();
            CommitReset();
            if (CanStep())
                _clock.Advance(elapsedSeconds, _canStep, _executeStep);
            CommitReset();
        }

        public bool TrySubmit(SimCommand command)
        {
            bool control = command.Kind is SimCommandKind.Pause or SimCommandKind.Resume;
            if (_run.AcceptsInput && (control || !_run.IsPaused) && _commands.TryEnqueue(command, control))
                return true;
            _commands.Reject(command);
            return false;
        }

        public void RequestHitStop(double durationSeconds) => _clock.RequestHitStop(durationSeconds);

        public void SetRoomAttempt(RoomAttemptId attempt, int firstStepIndex = 0)
        {
            if (!attempt.IsValid) throw new ArgumentException("Invalid attempt.", nameof(attempt));
            if (firstStepIndex < 0) throw new ArgumentOutOfRangeException(nameof(firstStepIndex));
            RequireOutsideStep();
            if (_run.Attempt.Equals(attempt)) throw new InvalidOperationException("Attempt identity must change.");
            if (_run.Attempt.IsValid && !_run.Attempt.Room.Equals(attempt.Room)) ClearParticipants();
            InvalidateAttempt();
            _run.SetAttempt(attempt);
            _stepIndex = firstStepIndex;
        }

        public void ExitRoom()
        {
            InvalidateAttempt();
            _run.SetAttempt(default);
            ClearRoomParticipants();
        }

        public void EndRun()
        {
            InvalidateAttempt();
            _run.EndRun();
            ClearRoomParticipants();
        }

        public void SetDurableSaveWait(bool waiting)
        {
            if (waiting) _commands.Clear();
            _run.SetDurableSaveWait(waiting);
        }

        public void RegisterParticipant(ISimulationStepParticipant.Phase phase, ISimulationStepParticipant participant)
        {
            RequireOutsideStep();
            _participants.Register(phase, participant);
        }

        public void ClearParticipants()
        {
            RequireOutsideStep();
            ClearRoomParticipants();
        }

        public void ClearRoom()
        {
            _run.ClearRoom();
            _commands.Clear();
        }

        private void ClearRoomParticipants()
        {
            if (_stepping) return;
            _participants.Clear();
            Rooms.ClearRegistrations();
        }

        private void InvalidateAttempt()
        {
            Rooms.Invalidate();
            _commands.Clear();
            _clock.Reset();
        }

        private void CommitReset()
        {
            if (!Rooms.Pending) return;
            var attempt = Rooms.Retry();
            _bus.EnqueueOutOfStep(new TrainingResetCompleted(attempt));
            _bus.DrainOutOfStep();
        }

        internal void RequireOutsideStep()
        {
            if (_stepping) throw new InvalidOperationException("Participants cannot change during a step.");
        }

        private bool CanStep()
        {
            if (Rooms.Pending || !_run.AcceptsInput) return false;
            while (!Rooms.Pending && _commands.TryTakeControl(out var control))
            {
                bool paused = control.Kind == SimCommandKind.Pause;
                _run.SetPaused(paused);
                if (paused) _commands.ClearGameplay();
                _commands.MarkApplied(control);
            }

            return !Rooms.Pending && _run.AcceptsInput && !_run.IsPaused;
        }

        private void ExecuteStep()
        {
            var attempt = _run.Attempt;
            int index = _stepIndex;
            _stepIndex = checked(index + 1);
            _bus.BeginStep(attempt, index);
            _stepping = true;
            try
            {
                _probe?.MarkStepBegin(attempt, index);
                _commands.ApplyGameplay();
                _participants.Step();
                _bus.Flush();
            }
            finally
            {
                _stepping = false;
                if (!_run.Attempt.IsValid) ClearRoomParticipants();
                _probe?.MarkStepEnd(attempt, index);
            }
        }
    }
}
