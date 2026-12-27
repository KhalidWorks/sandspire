namespace Sandspire.Contracts
{
    public readonly struct WalkConfig
    {
        public float SpeedUnitsPerSecond { get; }
        public float AccelerationUnitsPerSecondSquared { get; }
        public float BrakingUnitsPerSecondSquared { get; }

        public WalkConfig(float speedUnitsPerSecond, float accelerationUnitsPerSecondSquared,
            float brakingUnitsPerSecondSquared)
        {
            SpeedUnitsPerSecond = speedUnitsPerSecond;
            AccelerationUnitsPerSecondSquared = accelerationUnitsPerSecondSquared;
            BrakingUnitsPerSecondSquared = brakingUnitsPerSecondSquared;
        }
    }
}
