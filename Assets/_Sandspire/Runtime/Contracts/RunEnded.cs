using Sandspire.Foundation;

namespace Sandspire.Contracts
{
    public readonly struct RunEnded
    {
        public readonly RunId RunId;
        public readonly RunOutcome Outcome;
        public readonly OperationId? OperationId;
        public RunEnded(RunId runId, RunOutcome outcome, OperationId? operationId = null)
            => (RunId, Outcome, OperationId) = (runId, outcome, operationId);
    }
}
