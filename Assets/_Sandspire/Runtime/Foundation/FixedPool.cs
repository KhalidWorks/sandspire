using System;
using System.Collections.Generic;

namespace Sandspire.Foundation
{
    public sealed class FixedPool<T> where T : class
    {
        private readonly T[] _items;
        private readonly bool[] _available;
        private readonly Stack<int> _free;

        public FixedPool(int capacity, Func<T> factory)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            if (factory == null) throw new ArgumentNullException(nameof(factory));
            _items = new T[capacity];
            _available = new bool[capacity];
            _free = new Stack<int>(capacity);
            for (int i = 0; i < capacity; i++)
            {
                T item = factory();
                if (item == null || Find(item, i) >= 0)
                    throw new ArgumentException("Factory must produce distinct non-null instances.", nameof(factory));
                _items[i] = item;
                _available[i] = true;
            }
            for (int i = capacity - 1; i >= 0; i--) _free.Push(i);
        }

        public bool TryRent(out T item)
        {
            if (_free.Count == 0)
            {
                item = null;
                return false;
            }
            int index = _free.Pop();
            _available[index] = false;
            item = _items[index];
            return true;
        }

        public bool TryReturn(T item)
        {
            if (item == null) return false;
            int index = Find(item, _items.Length);
            if (index < 0 || _available[index]) return false;
            _available[index] = true;
            _free.Push(index);
            return true;
        }

        private int Find(T item, int count)
        {
            for (int i = 0; i < count; i++)
                if (ReferenceEquals(_items[i], item)) return i;
            return -1;
        }
    }
}
