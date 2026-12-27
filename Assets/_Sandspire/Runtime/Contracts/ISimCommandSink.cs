namespace Sandspire.Contracts
{
    public interface ISimCommandSink
    {
        // The host consumes FIFO at the input boundary before movement, preserving transitions across
        // zero-step frames and hit-stop. Submit neutral walk before aim start on the same promotion sample.
        // False reports rejection or overflow. Host pause control and lifecycle drops follow CONTRACTS §1 / ADR-0007.
        bool TrySubmit(SimCommand command);
    }
}
