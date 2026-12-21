using System;

namespace Sandspire.UI.Screens
{
    public static class DailyChallengeResultOrder
    {
        public static int Compare(
            (int Rooms, long Points, TimeSpan Duration, string Id) left,
            (int Rooms, long Points, TimeSpan Duration, string Id) right)
        {
            int order = right.Rooms.CompareTo(left.Rooms);
            if (order != 0) return order;
            order = right.Points.CompareTo(left.Points);
            if (order != 0) return order;
            order = left.Duration.CompareTo(right.Duration);
            if (order != 0) return order;
            return StringComparer.Ordinal.Compare(left.Id, right.Id);
        }
    }
}
