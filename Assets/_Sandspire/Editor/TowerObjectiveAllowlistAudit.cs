using System;
using System.Collections.Generic;

namespace Sandspire.Editor
{
    public static class TowerObjectiveAllowlistAudit
    {
        public static (
            IReadOnlyList<(string RoomId, string ObjectiveId)> DisallowedObjectives,
            IReadOnlyList<(string RoomId, string TowerId)> MissingAllowlists) Audit(
            IReadOnlyList<(string TowerId, IReadOnlyList<string> ObjectiveIds)> allowlists,
            IReadOnlyList<(string RoomId, string TowerId, IReadOnlyList<string> ObjectiveIds)> rooms)
        {
            var policies = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            foreach (var allowlist in allowlists)
            {
                policies.Add(allowlist.TowerId, new HashSet<string>(allowlist.ObjectiveIds, StringComparer.Ordinal));
            }

            var disallowed = new List<(string RoomId, string ObjectiveId)>();
            var missing = new List<(string RoomId, string TowerId)>();
            foreach (var room in rooms)
            {
                if (!policies.TryGetValue(room.TowerId, out var objectives))
                {
                    missing.Add((room.RoomId, room.TowerId));
                    continue;
                }

                foreach (var objective in room.ObjectiveIds)
                {
                    if (!objectives.Contains(objective))
                    {
                        disallowed.Add((room.RoomId, objective));
                    }
                }
            }

            return (disallowed, missing);
        }
    }
}
