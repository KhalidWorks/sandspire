using Sandspire.Rooms;

namespace Sandspire.Editor
{
    public static class ActiveSummonCapacityPreview
    {
        public static int Evaluate(int activeSummonedCount, int requestedSpawnCount)
        {
            return ActiveSummonCapacity.Evaluate(activeSummonedCount, requestedSpawnCount);
        }
    }
}
