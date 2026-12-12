using System;

namespace Sandspire.Contracts
{
    /// <summary>
    /// Dispatches committed notifications synchronously on the simulation thread.
    /// Payloads must be reference-free readonly structs. Combat decisions and kill charge
    /// restoration remain direct calls.
    /// </summary>
    public sealed class TypedEventBus
    {
        private const int TypeCapacity = 30;
        private readonly IEventChannel[] _channels = new IEventChannel[TypeCapacity];
        private int _count;

        /// <summary>
        /// Registers a listener in ascending order. The caller disposes the token on scope exit.
        /// Each distinct registered payload type occupies one slot for the lifetime of the bus.
        /// </summary>
        public EventSubscription Subscribe<T>(int order, Action<T> callback) where T : unmanaged
        {
            if (callback == null)
                throw new ArgumentNullException(nameof(callback));

            var channel = Find<T>();
            if (channel != null)
                return channel.Subscribe(order, callback);

            if (_count == _channels.Length)
                throw new InvalidOperationException("Simulation event type capacity exhausted.");

            channel = new EventChannel<T>();
            var subscription = channel.Subscribe(order, callback);
            _channels[_count++] = channel;
            return subscription;
        }

        /// <summary>Delivers a value copy to each current listener in ascending order.</summary>
        public void Dispatch<T>(T payload) where T : unmanaged => Find<T>()?.Dispatch(payload);

        private EventChannel<T> Find<T>() where T : unmanaged
        {
            for (int i = 0; i < _count; i++)
            {
                if (_channels[i] is EventChannel<T> channel)
                    return channel;
            }

            return null;
        }
    }
}
