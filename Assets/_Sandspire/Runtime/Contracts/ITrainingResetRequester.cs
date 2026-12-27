namespace Sandspire.Contracts
{
    public interface ITrainingResetRequester
    {
        public enum Reason : byte { Fall, Button }
        // Commit at a safe boundary even after clear. Reset takes precedence and diagnoses stale command drops.
        void RequestTrainingReset(Reason reason);
    }
}
