using System;
using System.Collections.Generic;

namespace Sandspire.Foundation
{
    public static class Ordered
    {
        // The source must remain stable; the comparer must define a deterministic total order.
        // A comparison failure may modify the populated prefix, which must then be discarded.
        public static int CopyKeys<TKey>(ICollection<TKey> keys, TKey[] destination, IComparer<TKey> comparer)
        {
            if (keys == null) throw new ArgumentNullException(nameof(keys));
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            if (comparer == null) throw new ArgumentNullException(nameof(comparer));
            int count = keys.Count;
            if (destination.Length < count)
                throw new ArgumentException("Destination is too short.", nameof(destination));
            keys.CopyTo(destination, 0);
            Array.Sort(destination, 0, count, comparer);
            for (int i = 1; i < count; i++)
                if (comparer.Compare(destination[i - 1], destination[i]) == 0)
                    throw new ArgumentException("Comparer must distinguish source keys.", nameof(comparer));
            return count;
        }
    }
}
