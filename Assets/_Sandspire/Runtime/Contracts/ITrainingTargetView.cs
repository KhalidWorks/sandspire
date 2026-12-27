using Sandspire.Foundation;
namespace Sandspire.Contracts
{
    // Training publishes TrainingHitConfirmed and then TrainingTargetKilled (if killed) after direct consequences.
    public interface ITrainingTargetView
    {
        // The entity ID includes the attempt. Return false for stale or unknown targets.
        bool TryGetTarget(EntityId targetId, out TrainingTargetSnapshot snapshot);
    }
}
