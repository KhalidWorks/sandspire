using System;
using System.Collections.Generic;

namespace Sandspire.Editor
{
    public static class CharacterTextureBudgetAudit
    {
        public readonly struct CharacterTextureMeasurement
        {
            public CharacterTextureMeasurement(string assetId, bool isCharacter, int width, int height)
            {
                AssetId = assetId;
                IsCharacter = isCharacter;
                Width = width;
                Height = height;
            }

            public string AssetId { get; }
            public bool IsCharacter { get; }
            public int Width { get; }
            public int Height { get; }
        }

        public static IReadOnlyList<CharacterTextureMeasurement> Audit(
            IReadOnlyList<CharacterTextureMeasurement> measurements)
        {
            if (measurements == null)
                throw new ArgumentNullException(nameof(measurements));

            var findings = new List<CharacterTextureMeasurement>();
            foreach (var measurement in measurements)
            {
                Validate(measurement);
                if (measurement.IsCharacter && (measurement.Width >= 4096 || measurement.Height >= 4096))
                    findings.Add(measurement);
            }
            return findings;
        }

        private static void Validate(CharacterTextureMeasurement measurement)
        {
            if (string.IsNullOrWhiteSpace(measurement.AssetId) || measurement.Width <= 0 || measurement.Height <= 0)
                throw new ArgumentException("Measurements require an asset ID and positive dimensions.");
        }
    }
}
