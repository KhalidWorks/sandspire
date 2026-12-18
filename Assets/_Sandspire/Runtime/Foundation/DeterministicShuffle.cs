using System;

namespace Sandspire.Foundation
{
    public static class DeterministicShuffle
    {
        public static void Shuffle<T>(T[] items, DeterministicRng rng)
        {
            if (items == null)
                throw new ArgumentNullException(nameof(items));
            if (rng == null)
                throw new ArgumentNullException(nameof(rng));

            for (int i = items.Length - 1; i > 0; i--)
            {
                int index = BoundedRandomDraw.NextInt(rng, i + 1);
                T value = items[i];
                items[i] = items[index];
                items[index] = value;
            }
        }
    }
}
