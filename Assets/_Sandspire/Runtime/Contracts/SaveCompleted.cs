using Sandspire.Foundation;

namespace Sandspire.Contracts
{
    public readonly struct SaveCompleted
    {
        public readonly SaveRequestId SaveRequestId;
        public SaveCompleted(SaveRequestId saveRequestId)
            => SaveRequestId = saveRequestId;
    }
}
