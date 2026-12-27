namespace Sandspire.Contracts
{
    public interface IAimSlowdownSettingsTarget
    {
        // Apply a unitless accumulator-time multiplier before frame time conversion.
        void ApplyAimTimeScale(double timeScale);
    }
}
