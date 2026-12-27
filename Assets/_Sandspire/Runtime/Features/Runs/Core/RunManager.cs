using Sandspire.Contracts;
using Sandspire.Foundation;

namespace Sandspire.Runs
{
    // The simulation-facing state of the current run. PR-048 adds the full run flow.
    public sealed class RunManager : IRunPauseView
    {
        public bool IsPaused { get; private set; }
        public bool IsWaitingForDurableSave { get; private set; }
        public RoomAttemptId Attempt { get; private set; }

        internal bool AcceptsInput => Attempt.IsValid && !IsWaitingForDurableSave;

        internal void SetPaused(bool paused) => IsPaused = paused;
        internal void SetDurableSaveWait(bool waiting) => IsWaitingForDurableSave = waiting;
        internal void SetAttempt(RoomAttemptId attempt) => Attempt = attempt;

        internal void EndRun()
        {
            Attempt = default;
            IsPaused = false;
            IsWaitingForDurableSave = false;
        }
    }
}
