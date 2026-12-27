namespace Sandspire.Contracts
{
    /// <summary>Injected application-boundary source of opaque unique tokens.</summary>
    public interface IIdGenerator
    {
        // Callers wrap the token in a Foundation RunId, RoomAttemptId, TransactionId, OperationId
        // or SaveRequestId. Record it as input and keep it independent of simulation state and decisions.
        string NewId();
    }
}
