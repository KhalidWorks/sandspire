namespace Sandspire.Contracts
{
    public readonly struct MeasurementSummary
    {
        public MeasurementValue InputToSimulationSeconds { get; }
        public MeasurementValue InputToRenderSeconds { get; }
        public MeasurementValue StepSeconds { get; }
        public MeasurementValue FrameSeconds { get; }
        public MeasurementValue AllocationBytes { get; }

        public MeasurementSummary(
            (MeasurementValue SimulationSeconds, MeasurementValue RenderSeconds) inputLatency,
            MeasurementValue stepSeconds, MeasurementValue frameSeconds, MeasurementValue allocationBytes)
        {
            (InputToSimulationSeconds, InputToRenderSeconds) = inputLatency;
            (StepSeconds, FrameSeconds, AllocationBytes) = (stepSeconds, frameSeconds, allocationBytes);
        }
    }
}
