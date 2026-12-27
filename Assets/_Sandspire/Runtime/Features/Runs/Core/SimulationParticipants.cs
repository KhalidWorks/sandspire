using System;
using Sandspire.Contracts;
using Sandspire.Foundation;
using Phase = Sandspire.Contracts.ISimulationStepParticipant.Phase;

namespace Sandspire.Runs
{
    internal sealed class SimulationParticipants
    {
        private const int CapacityPerPhase = 16;
        private readonly ISimulationStepParticipant[] _movement = new ISimulationStepParticipant[CapacityPerPhase];
        private readonly ISimulationStepParticipant[] _trainingHits = new ISimulationStepParticipant[CapacityPerPhase];
        private int _movementCount;
        private int _trainingHitCount;

        public void Register(Phase phase, ISimulationStepParticipant participant)
        {
            if (participant == null) throw new ArgumentNullException(nameof(participant));
            switch (phase)
            {
                case Phase.Movement: Append(_movement, ref _movementCount, participant); break;
                case Phase.TrainingHits: Append(_trainingHits, ref _trainingHitCount, participant); break;
                default: throw new ArgumentOutOfRangeException(nameof(phase));
            }
        }

        public void Clear()
        {
            Array.Clear(_movement, 0, _movementCount);
            Array.Clear(_trainingHits, 0, _trainingHitCount);
            _movementCount = 0;
            _trainingHitCount = 0;
        }

        public void Step()
        {
            Execute(_movement, _movementCount);
            Execute(_trainingHits, _trainingHitCount);
        }

        private static void Append(
            ISimulationStepParticipant[] phase, ref int count, ISimulationStepParticipant participant)
        {
            if (count == phase.Length) throw new InvalidOperationException("Simulation phase is full.");
            phase[count++] = participant;
        }

        private static void Execute(ISimulationStepParticipant[] phase, int count)
        {
            for (int i = 0; i < count; i++)
                phase[i].Step(FixedStepClock.StepSeconds);
        }
    }
}
