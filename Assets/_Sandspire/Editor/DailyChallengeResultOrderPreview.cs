using System;
using Sandspire.UI.Screens;

namespace Sandspire.Editor
{
    public static class DailyChallengeResultOrderPreview
    {
        public static int Compare(
            (int Rooms, long Points, TimeSpan Duration, string Id) left,
            (int Rooms, long Points, TimeSpan Duration, string Id) right)
        {
            return DailyChallengeResultOrder.Compare(left, right);
        }
    }
}
