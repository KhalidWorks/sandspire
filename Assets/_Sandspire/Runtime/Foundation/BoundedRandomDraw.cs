using System;

namespace Sandspire.Foundation
{
    public static class BoundedRandomDraw
    {
        public static int NextInt(DeterministicRng rng, int exclusiveUpperBound)
        {
            if (rng == null)
                throw new ArgumentNullException(nameof(rng));
            if (exclusiveUpperBound <= 0)
                throw new ArgumentOutOfRangeException(nameof(exclusiveUpperBound));

            ulong bound = (ulong)exclusiveUpperBound;
            ulong cutoff = unchecked(0UL - bound) % bound;
            ulong word;
            do
            {
                word = rng.NextUInt64();
            } while (word < cutoff);

            return (int)(word % bound);
        }
    }
}
