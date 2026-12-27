namespace Sandspire.Contracts
{
    public interface ICameraFeelSettingsTarget
    {
        // Set hero height as a fraction of playable viewport height before presentation.
        void ApplyHeroHeightFraction(float heroHeightFraction);
    }
}
