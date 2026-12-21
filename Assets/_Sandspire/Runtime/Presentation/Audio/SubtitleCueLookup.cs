#nullable enable
using System.Collections.Generic;

namespace Sandspire.Presentation.Audio
{
    public static class SubtitleCueLookup
    {
        public static string? Find(
            bool enabled,
            double position,
            IReadOnlyList<(double Start, double End, string Key)> cues)
        {
            if (!enabled)
                return null;

            for (int i = 0; i < cues.Count; i++)
            {
                var cue = cues[i];
                if (position < cue.Start)
                    return null;
                if (position < cue.End)
                    return cue.Key;
            }

            return null;
        }
    }
}
