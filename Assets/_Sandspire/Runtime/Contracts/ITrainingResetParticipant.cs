using Sandspire.Foundation;

namespace Sandspire.Contracts
{
    public interface ITrainingResetParticipant
    {
        // The host calls participants synchronously in stable registration order under the fresh attempt ID.
        // Register movement, the injected aim policy, then training in that relative order.
        void ResetTraining(RoomAttemptId attempt);
    }
}
