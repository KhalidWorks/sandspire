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

        public readonly struct CommandRoutes
        {
            internal readonly Action<WalkIntent> Walk;
            internal readonly Action<SimCommand> Aim;
            internal readonly Action Recenter;

            public CommandRoutes(Action<WalkIntent> walk, Action<SimCommand> aim, Action recenter)
            {
                Walk = walk ?? throw new ArgumentNullException(nameof(walk));
                Aim = aim ?? throw new ArgumentNullException(nameof(aim));
                Recenter = recenter ?? throw new ArgumentNullException(nameof(recenter));
            }

            internal bool IsValid => Walk != null && Aim != null && Recenter != null;
        }

        public SimulationHost(RunManager run, TypedEventBus bus, ISimulationLog log, CommandRoutes routes)
        {
            _run = run ?? throw new ArgumentNullException(nameof(run));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            if (!routes.IsValid) throw new ArgumentException("Command routes are required.", nameof(routes));
            _clock = new FixedStepClock(log);
            _commands = new SimulationCommandQueue(log, routes);
            _canStep = CanStep;
            _executeStep = ExecuteStep;
        }

        public double InterpolationFraction => _clock.InterpolationFraction;

        public void Tick(double elapsedSeconds)
        {
            _bus.DrainOutOfStep();
            if (CanStep())
                _clock.Advance(elapsedSeconds, _canStep, _executeStep);
        }

        public bool TrySubmit(SimCommand command)
        {
            bool control = command.Kind is SimCommandKind.Pause or SimCommandKind.Resume;
            return _run.AcceptsInput && (control || !_run.IsPaused) && _commands.TryEnqueue(command, control);
        }

        public void RequestHitStop(double durationSeconds) => _clock.RequestHitStop(durationSeconds);

        public void SetRoomAttempt(RoomAttemptId attempt, int firstStepIndex = 0)
        {
            if (!attempt.IsValid) throw new ArgumentException("Invalid attempt.", nameof(attempt));
            if (firstStepIndex < 0) throw new ArgumentOutOfRangeException(nameof(firstStepIndex));
            _commands.Clear();
            _run.SetAttempt(attempt);
            _stepIndex = firstStepIndex;
        }

        public void ExitRoom()
        {
            _commands.Clear();
            _run.SetAttempt(default);
        }

        public void EndRun()
        {
            _commands.Clear();
            _run.EndRun();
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
            _participants.Clear();
        }

        private void RequireOutsideStep()
        {
            if (_stepping) throw new InvalidOperationException("Participants cannot change during a step.");
        }

        private bool CanStep()
        {
            if (!_run.AcceptsInput) return false;
            while (_commands.TryTakeControl(out var control))
            {
                bool paused = control.Kind == SimCommandKind.Pause;
                _run.SetPaused(paused);
                if (paused) _commands.ClearGameplay();
            }

            return !_run.IsPaused;
        }

        private void ExecuteStep()
        {
            _bus.BeginStep(_run.Attempt, _stepIndex);
            _stepIndex++;
            _stepping = true;
            try
            {
                _commands.ApplyGameplay();
                _participants.Step();
                _bus.Flush();
            }
            finally
            {
                _stepping = false;
            }
        }
    }
}
