namespace Sandspire.Contracts
{
    public interface IMeasurementSummaryView
    {
        // Copy current results. Rejected and replaced outcomes are excluded from success latencies.
        MeasurementSummary Summary { get; }
    }
}
