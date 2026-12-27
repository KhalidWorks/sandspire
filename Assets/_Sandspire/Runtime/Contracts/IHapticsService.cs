namespace Sandspire.Contracts
{
    public interface IHapticsService
    {
        bool IsEnabled { get; }
        void SetEnabled(bool enabled);
        void Pulse(double durationSeconds);
    }
}
