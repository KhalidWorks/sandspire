using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sandspire.Editor
{
    public static class TextureCompressionAudit
    {
        public enum FindingReason { Unmeasured, NonAstc }

        public readonly struct Row
        {
            public Row(string assetId, TextureFormat? format)
            {
                AssetId = assetId;
                Format = format;
            }

            public string AssetId { get; }
            public TextureFormat? Format { get; }
        }

        public readonly struct Finding
        {
            public Finding(string assetId, TextureFormat? format, FindingReason reason)
            {
                AssetId = assetId;
                Format = format;
                Reason = reason;
            }

            public string AssetId { get; }
            public TextureFormat? Format { get; }
            public FindingReason Reason { get; }
        }

        public static IReadOnlyList<Finding> Audit(IReadOnlyList<Row> rows)
        {
            if (rows == null) throw new ArgumentNullException(nameof(rows));
            var findings = new List<Finding>();
            foreach (var row in rows)
            {
                if (string.IsNullOrWhiteSpace(row.AssetId))
                    throw new ArgumentException("Asset ID must not be blank.", nameof(rows));
                if (!row.Format.HasValue)
                    findings.Add(new Finding(row.AssetId, null, FindingReason.Unmeasured));
                else if (!IsAstc(row.Format.Value))
                    findings.Add(new Finding(row.AssetId, row.Format, FindingReason.NonAstc));
            }
            return findings;
        }

        private static bool IsAstc(TextureFormat format)
        {
            return IsLdr(format) || IsHdr(format);
        }

        private static bool IsLdr(TextureFormat format)
        {
            switch (format)
            {
                case TextureFormat.ASTC_4x4:
                case TextureFormat.ASTC_5x5:
                case TextureFormat.ASTC_6x6:
                case TextureFormat.ASTC_8x8:
                case TextureFormat.ASTC_10x10:
                case TextureFormat.ASTC_12x12:
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsHdr(TextureFormat format)
        {
            switch (format)
            {
                case TextureFormat.ASTC_HDR_4x4:
                case TextureFormat.ASTC_HDR_5x5:
                case TextureFormat.ASTC_HDR_6x6:
                case TextureFormat.ASTC_HDR_8x8:
                case TextureFormat.ASTC_HDR_10x10:
                case TextureFormat.ASTC_HDR_12x12:
                    return true;
                default:
                    return false;
            }
        }
    }
}
