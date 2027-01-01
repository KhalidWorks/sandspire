using Sandspire.Foundation;
namespace Sandspire.Contracts
{
    public readonly struct ReplayPosition
    {
        // Sequence strictly increases across every record and attempt. Steps use FixedStepClock.StepSeconds.
        public readonly ulong Sequence;
        public readonly RoomAttemptId Attempt;
        // OutsideStep indexes the next step. Ordinal orders records within the step or outside-step boundary.
        public readonly (int StepIndex, int Ordinal, bool OutsideStep) Boundary;
        public ReplayPosition(ulong sequence, RoomAttemptId attempt, (int StepIndex, int Ordinal, bool OutsideStep) at)
            => (Sequence, Attempt, Boundary) = (sequence, attempt, at);
    }
}
