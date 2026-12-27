namespace Sandspire.Contracts
{
    public interface IUtcClock
    {
        // Injected UTC time (zero offset) recorded only for ledger timestamps.
        System.DateTimeOffset UtcNow { get; }
    }
}
