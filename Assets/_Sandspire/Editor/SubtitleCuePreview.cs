#nullable enable
using System.Collections.Generic;
using Sandspire.Presentation.Audio;

namespace Sandspire.Editor
{
    public static class SubtitleCuePreview
    {
        public static string? Find(
            bool enabled,
            double position,
            IReadOnlyList<(double Start, double End, string Key)> cues)
        {
            return SubtitleCueLookup.Find(enabled, position, cues);
        }
    }
}
