namespace Sandspire.Contracts
{
    public interface ISimulationStepParticipant
    {
        // Host order: input, movement and swept collision, training hits and consequences, event flush.
        public enum Phase { Movement = 0, TrainingHits = 1 }

        // The host invokes participants synchronously in stable registration order within each phase.
        void Step(double stepSeconds);
    }
}
