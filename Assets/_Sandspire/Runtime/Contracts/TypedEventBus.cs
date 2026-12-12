using System;
using Sandspire.Foundation;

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

        private readonly FixedBuffer<IEventChannel> _combat = new FixedBuffer<IEventChannel>(128);
        private readonly FixedBuffer<IEventChannel> _room = new FixedBuffer<IEventChannel>(512);
        private readonly bool[] _roomOrder;
        private readonly ISimulationLog _log;
        private EventId _step;
        private int _nextDelivery;
        private bool _delivering;
        public enum Partition { Combat = 1, Room = 2 }

        public TypedEventBus() : this(null) { }

        public TypedEventBus(ISimulationLog log)
        {
            _log = log;
            _roomOrder = new bool[_combat.Capacity + _room.Capacity];
        }

        public void Prepare<T>() where T : unmanaged => GetOrAdd<T>().Prepare(_roomOrder.Length);
        public EventSubscription SubscribeQueued<T>(int order, Action<EventId, T> callback) where T : unmanaged =>
            GetOrAdd<T>().SubscribeQueued(order, callback, _roomOrder.Length);

        public void BeginStep(RoomAttemptId attempt, int stepIndex)
        {
            RejectDuringDelivery();
            if (_step.IsValid)
                throw new InvalidOperationException("The previous event step is still open.");
            _step = new EventId(attempt, stepIndex, 0);
            _nextDelivery = 0;
        }

        public EventId Enqueue<T>(Partition partition, T payload) where T : unmanaged
        {
            RejectDuringDelivery();
            if (!_step.IsValid || _nextDelivery != 0)
                throw new InvalidOperationException("Enqueue requires an open step before flushing.");
            var queue = partition switch
            {
                Partition.Combat => _combat,
                Partition.Room => _room,
                _ => throw new ArgumentOutOfRangeException(nameof(partition))
            };
            var channel = Find<T>();
            if (channel == null || !channel.IsPrepared)
                throw new InvalidOperationException("Prepare the queued payload type before enqueue.");
            if (!queue.TryEnqueue(channel))
            {
                int attempted = queue.Count + 1;
                _log?.RecordCapacityOverflow(new SimulationCapacityOverflow((int)partition, queue.Capacity, attempted));
                throw new InvalidOperationException(
                    $"{partition} event capacity {queue.Capacity}, attempted {attempted}.");
            }
            int index = _combat.Count + _room.Count - 1;
            channel.CopyToQueue(index, payload);
            _roomOrder[index] = partition == Partition.Room;
            return IdAt(index);
        }

        /// <summary>Closes the step. After a listener throws, retry to drain only untouched notifications.</summary>
        public void Flush()
        {
            RejectDuringDelivery();
            if (!_step.IsValid)
                throw new InvalidOperationException("Flush requires an open event step.");
            _delivering = true;
            try
            {
                while (_combat.Count + _room.Count != 0)
                {
                    int index = _nextDelivery++;
                    var queue = _roomOrder[index] ? _room : _combat;
                    queue.TryDequeue(out var channel);
                    channel.DeliverQueued(index, IdAt(index));
                }
            }
            finally
            {
                if (_combat.Count + _room.Count == 0)
                    _step = default;
                _delivering = false;
            }
        }

        private EventId IdAt(int sequence) => new EventId(_step.Attempt, _step.StepSequence, sequence);

        private void RejectDuringDelivery()
        {
            if (_delivering)
                throw new InvalidOperationException("Simulation event delivery cannot be reentered.");
        }

        /// <summary>
        /// Registers a listener in ascending order. The caller disposes the token on scope exit.
        /// Each distinct registered payload type occupies one slot for the lifetime of the bus.
        /// </summary>
        public EventSubscription Subscribe<T>(int order, Action<T> callback) where T : unmanaged
        {
            if (callback == null)
                throw new ArgumentNullException(nameof(callback));

            return GetOrAdd<T>().Subscribe(order, callback);
        }

        /// <summary>Delivers a value copy to each current listener in ascending order.</summary>
        public void Dispatch<T>(T payload) where T : unmanaged
        {
            RejectDuringDelivery();
            _delivering = true;
            try
            {
                Find<T>()?.Dispatch(payload);
            }
            finally
            {
                _delivering = false;
            }
        }

        private EventChannel<T> GetOrAdd<T>() where T : unmanaged
        {
            var channel = Find<T>();
            if (channel != null)
                return channel;
            if (_count == _channels.Length)
                throw new InvalidOperationException("Simulation event type capacity exhausted.");
            channel = new EventChannel<T>();
            _channels[_count++] = channel;
            return channel;
        }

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
