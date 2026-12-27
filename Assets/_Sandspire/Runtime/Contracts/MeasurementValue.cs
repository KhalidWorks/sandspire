namespace Sandspire.Contracts
{
    /// <summary>Default is absent. Construction marks a value present, including zero.</summary>
    public readonly struct MeasurementValue
    {
        public double Value { get; }
        public bool IsValid { get; }

        public MeasurementValue(double value) => (Value, IsValid) = (value, true);
    }
}
