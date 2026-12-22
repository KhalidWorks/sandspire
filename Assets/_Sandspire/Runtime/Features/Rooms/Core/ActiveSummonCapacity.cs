using System;

namespace Sandspire.Rooms
{
    public static class ActiveSummonCapacity
    {
        public static int Evaluate(int activeSummonedCount, int requestedSpawnCount)
        {
            if (activeSummonedCount < 0 || activeSummonedCount > 6 || requestedSpawnCount < 0)
            {
                return 0;
            }

            return Math.Min(requestedSpawnCount, 6 - activeSummonedCount);
        }
    }
}
