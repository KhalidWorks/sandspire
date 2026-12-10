namespace Sandspire.Foundation
{
    // Implementations are constructed outside the step and must preserve state and call order without allocation.
    public interface ISimulationLog
    {
        void RecordCapacityOverflow(in SimulationCapacityOverflow overflow);
        void RecordSimulationOverrun(double discardedSeconds);
    }
}
