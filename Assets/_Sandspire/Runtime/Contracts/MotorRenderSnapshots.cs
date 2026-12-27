namespace Sandspire.Contracts
{
    public readonly struct MotorRenderSnapshots
    {
        public MotorSnapshot Previous { get; }
        public MotorSnapshot Current { get; }
        // Clock fraction in [0, 1) for presentation between completed snapshots.
        public double InterpolationFraction { get; }

        public MotorRenderSnapshots(MotorSnapshot previous, MotorSnapshot current, double interpolationFraction)
            => (Previous, Current, InterpolationFraction) = (previous, current, interpolationFraction);
    }
}
