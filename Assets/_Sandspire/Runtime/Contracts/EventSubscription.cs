using System;

namespace Sandspire.Contracts
{
    /// <summary>A scope-owned token. Disposing any copy removes the same registration.</summary>
    public readonly struct EventSubscription : IDisposable
    {
        private readonly IEventChannel _channel;
        private readonly ulong _id;

        internal EventSubscription(IEventChannel channel, ulong id)
        {
            _channel = channel;
            _id = id;
        }

        public void Dispose() => _channel?.Unsubscribe(_id);
    }
}
