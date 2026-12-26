namespace Sandspire.Contracts
{
    /// <summary>Read-only access to the pause state owned by RunManager.</summary>
    public interface IRunPauseView
    {
        bool IsPaused { get; }
    }
}
