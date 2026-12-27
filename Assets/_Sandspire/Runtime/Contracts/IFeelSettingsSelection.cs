namespace Sandspire.Contracts
{
    public interface IFeelSettingsSelection
    {
        // Indices refer to the corresponding option family on IFeelSettingsView.
        void RequestCameraOption(int optionIndex);
        void RequestAimSlowdownOption(int optionIndex);
        void RequestTrainingHitStopOption(int optionIndex);
    }
}
