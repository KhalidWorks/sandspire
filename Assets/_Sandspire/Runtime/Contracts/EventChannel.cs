using System;
using System.Runtime.CompilerServices;
using Sandspire.Foundation;

namespace Sandspire.Contracts
{
    internal interface IEventChannel
    {
        void Unsubscribe(ulong id);
        void DeliverQueued(int index, EventId id);
    }

    internal sealed class EventChannel<T> : IEventChannel where T : struct
    {
        internal static readonly bool IsEligible = !RuntimeHelpers.IsReferenceOrContainsReferences<T>()
            || IsCombatContract || typeof(T) == typeof(RoomCleared) || typeof(T) == typeof(RunEnded)
            || typeof(T) == typeof(RewardGranted) || typeof(T) == typeof(SaveCompleted)
            || typeof(T) == typeof(TrainingResetCompleted);

        private static bool IsCombatContract => typeof(T) == typeof(DashStarted) || typeof(T) == typeof(HitResolved)
            || typeof(T) == typeof(TrainingHitConfirmed) || typeof(T) == typeof(TrainingTargetKilled)
            || typeof(T) == typeof(EnemyKilled) || typeof(T) == typeof(PlayerDamaged)
            || typeof(T) == typeof(PlayerDied);

        private const int ListenerCapacity = 5;
        private readonly Listener[] _listeners = new Listener[ListenerCapacity];
        private int _count;
        private ulong _lastId;
        private T[] _queued;
        private EventId _queuedId;

        internal bool IsPrepared => _queued != null;

        internal void Prepare(int capacity) => _queued ??= new T[capacity];

        internal void CopyToQueue(int index, T payload) => _queued[index] = payload;

        internal EventSubscription SubscribeQueued(int order, Action<EventId, T> callback, int capacity)
        {
            if (callback == null)
                throw new ArgumentNullException(nameof(callback));

            Prepare(capacity);
            return Subscribe(order, payload =>
            {
                if (_queuedId.IsValid)
                    callback(_queuedId, payload);
            });
        }

        public void DeliverQueued(int index, EventId id)
        {
            T payload = _queued[index];
            _queued[index] = default;
            _queuedId = id;
            try
            {
                Dispatch(payload);
            }
            finally
            {
                _queuedId = default;
            }
        }

        internal EventSubscription Subscribe(int order, Action<T> callback)
        {
            int index = 0;
            while (index < _count && _listeners[index].Order < order)
                index++;

            if (index < _count && _listeners[index].Order == order)
                throw new ArgumentException("Listener order must be unique within a payload type.", nameof(order));

            if (_count == _listeners.Length)
                throw new InvalidOperationException("Simulation event listener capacity exhausted.");

            ulong id = checked(++_lastId);
            Array.Copy(_listeners, index, _listeners, index + 1, _count - index);
            _listeners[index] = new Listener(order, id, callback);
            _count++;
            return new EventSubscription(this, id);
        }

        internal void Dispatch(T payload)
        {
            int index = 0;
            while (index < _count)
            {
                int order = _listeners[index].Order;
                ulong id = _listeners[index].Id;
                _listeners[index].Callback(payload);

                // A callback can dispose a scope and shift the sorted entries.
                if (_listeners[index].Id == id)
                    index++;
                else
                    index = FindAfter(order);
            }
        }

        public void Unsubscribe(ulong id)
        {
            for (int i = 0; i < _count; i++)
            {
                if (_listeners[i].Id != id)
                    continue;

                _count--;
                Array.Copy(_listeners, i + 1, _listeners, i, _count - i);
                Array.Clear(_listeners, _count, 1);
                return;
            }
        }

        private int FindAfter(int order)
        {
            int index = 0;
            while (index < _count && _listeners[index].Order <= order)
                index++;

            return index;
        }

        private readonly struct Listener
        {
            internal readonly int Order;
            internal readonly ulong Id;
            internal readonly Action<T> Callback;

            internal Listener(int order, ulong id, Action<T> callback)
            {
                Order = order;
                Id = id;
                Callback = callback;
            }
        }
    }
}
