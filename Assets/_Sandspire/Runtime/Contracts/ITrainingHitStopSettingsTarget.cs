namespace Sandspire.Contracts
{
    public interface ITrainingHitStopSettingsTarget
    {
        // Apply at the simulation boundary. Durations are unscaled seconds.
        void ApplyTrainingHitStop(double normalSeconds, double killingSeconds);
    }
}
