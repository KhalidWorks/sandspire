using Sandspire.Foundation;

namespace Sandspire.Contracts
{
    // Host queues after all participants return and delivers out of step before the first fresh step.
    public readonly struct TrainingResetCompleted
    {
        public RoomAttemptId Attempt { get; }
        public TrainingResetCompleted(RoomAttemptId attempt) => Attempt = attempt;
    }
}
