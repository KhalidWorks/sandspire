namespace Sandspire.Contracts
{
    public interface IHitStopRequester
    {
        // The host applies hit-stop after the current step completes.
        // Overlap uses the maximum of the remaining stop and the requested duration.
        void RequestHitStop(double durationSeconds);
    }
}
