using System;
using System.Collections.Generic;

namespace Sandspire.Editor
{
    public static class MeshLodOrderAudit
    {
        public static IReadOnlyList<string> Audit(string assetId, int? lod0, int? lod1, int? lod2)
        {
            int?[] totals = { lod0, lod1, lod2 };
            for (int tier = 0; tier < totals.Length; tier++)
            {
                if (totals[tier].HasValue && totals[tier].Value < 0)
                    throw new ArgumentOutOfRangeException($"lod{tier}");
            }

            var findings = new List<string>();
            for (int tier = 0; tier < totals.Length; tier++)
            {
                if (!totals[tier].HasValue)
                    findings.Add($"{assetId}: LOD{tier} missing");
                if (tier > 0 && totals[tier - 1].HasValue && totals[tier].HasValue &&
                    totals[tier].Value >= totals[tier - 1].Value)
                {
                    findings.Add($"{assetId}: LOD{tier - 1} ({totals[tier - 1].Value}) -> " +
                        $"LOD{tier} ({totals[tier].Value}) does not decrease");
                }
            }
            return findings;
        }
    }
}
