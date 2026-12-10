namespace Sandspire.Foundation
{
    public readonly struct SimulationCapacityOverflow
    {
        public int SourceId { get; }
        public int Capacity { get; }
        public int AttemptedCount { get; }

        public SimulationCapacityOverflow(int sourceId, int capacity, int attemptedCount)
        {
            SourceId = sourceId;
            Capacity = capacity;
            AttemptedCount = attemptedCount;
        }
    }
}
