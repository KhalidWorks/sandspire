using System;
using System.Collections.Generic;

namespace Sandspire.Foundation
{
    public sealed class FixedBuffer<T>
    {
        private readonly Queue<T> _items;

        public FixedBuffer(int capacity)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            Capacity = capacity;
            _items = new Queue<T>(capacity);
        }

        public int Capacity { get; }
        public int Count => _items.Count;

        public bool TryEnqueue(T item)
        {
            if (Count == Capacity) return false;
            _items.Enqueue(item);
            return true;
        }

        public bool TryDequeue(out T item)
        {
            if (Count == 0)
            {
                item = default;
                return false;
            }
            item = _items.Dequeue();
            return true;
        }

        public void Clear() => _items.Clear();
    }
}
