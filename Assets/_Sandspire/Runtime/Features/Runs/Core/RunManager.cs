using System;
using Sandspire.Contracts;
using Sandspire.Foundation;

namespace Sandspire.Runs
{
    // The simulation-facing state of the current run. PR-048 adds the full run flow.
    public sealed class RunManager : IRunPauseView
    {
        private readonly IIdGenerator _ids;

        public RunManager(IIdGenerator ids = null) => _ids = ids;

        public RunId Id { get; private set; }
        public ulong Seed { get; private set; }
        public bool IsRoomCleared { get; private set; }
        public bool IsPaused { get; private set; }
        public bool IsWaitingForDurableSave { get; private set; }
        public RoomAttemptId Attempt { get; private set; }

        internal bool AcceptsInput => Attempt.IsValid && !IsWaitingForDurableSave && !IsRoomCleared;

        public void StartRun(RunStartRequest request, RunId recordedId = default)
        {
            if (Id.IsValid || Attempt.IsValid) throw new InvalidOperationException("End the current run first.");
            Id = recordedId.IsValid ? recordedId : new RunId(NewToken());
            Seed = request.Seed;
        }

        internal string NewToken() =>
            (_ids ?? throw new InvalidOperationException("Live identities require an ID generator.")).NewId();

        internal void ClearRoom() => IsRoomCleared = Attempt.IsValid;
        internal void SetPaused(bool paused) => IsPaused = paused;
        internal void SetDurableSaveWait(bool waiting) => IsWaitingForDurableSave = waiting;
        internal void SetAttempt(RoomAttemptId attempt) => (Attempt, IsRoomCleared) = (attempt, false);

        internal void EndRun()
        {
            SetAttempt(default);
            Id = default;
            Seed = 0;
            IsPaused = false;
            IsWaitingForDurableSave = false;
        }
    }
}
