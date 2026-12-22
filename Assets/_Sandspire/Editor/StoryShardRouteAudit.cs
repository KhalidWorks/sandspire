using System;
using System.Collections.Generic;
using System.Linq;

namespace Sandspire.Editor
{
    public static class StoryShardRouteAudit
    {
        public static string[] FindMissingFromOasis(
            IEnumerable<string> requiredShardIds,
            IEnumerable<string> oasisRouteIds,
            IEnumerable<string> shardRouteIds)
        {
            // The risky route does not determine whether Oasis covers the required set.
            _ = shardRouteIds;
            return requiredShardIds.Except(oasisRouteIds, StringComparer.Ordinal)
                .OrderBy(id => id, StringComparer.Ordinal)
                .ToArray();
        }
    }
}
