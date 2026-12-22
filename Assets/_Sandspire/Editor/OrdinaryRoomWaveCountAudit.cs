using System.Collections.Generic;

namespace Sandspire.Editor
{
    public static class OrdinaryRoomWaveCountAudit
    {
        public static IReadOnlyList<string> Audit(IReadOnlyList<(string RoomId, int? WaveCount)> rooms)
        {
            var failures = new List<string>();
            foreach (var room in rooms)
            {
                if (!room.WaveCount.HasValue || room.WaveCount.Value < 1 || room.WaveCount.Value > 3)
                {
                    failures.Add(room.RoomId);
                }
            }

            return failures;
        }
    }
}
