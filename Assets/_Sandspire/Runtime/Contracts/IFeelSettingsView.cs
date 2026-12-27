namespace Sandspire.Contracts
{
    // Each family uses zero-based indices. Camera height is a fraction of playable viewport height.
    public interface IFeelSettingsView
    {
        int CameraOptionCount { get; }
        float GetCameraHeroHeightFraction(int optionIndex);
        int EffectiveCameraOption { get; }
        float AppliedCameraHeroHeightFraction { get; }
        int AimSlowdownOptionCount { get; }
        double GetAimTimeScale(int optionIndex);
        int EffectiveAimSlowdownOption { get; }
        double AppliedAimTimeScale { get; }
        int TrainingHitStopOptionCount { get; }
        (double NormalSeconds, double KillingSeconds) GetTrainingHitStop(int optionIndex);
        int EffectiveTrainingHitStopOption { get; }
        (double NormalSeconds, double KillingSeconds) AppliedTrainingHitStop { get; }
    }
}
