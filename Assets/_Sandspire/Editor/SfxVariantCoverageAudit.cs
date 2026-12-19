using System;
using System.Collections.Generic;

namespace Sandspire.Editor
{
    public static class SfxVariantCoverageAudit
    {
        public sealed class CueGroup
        {
            public CueGroup(string cueId, IReadOnlyList<string> clipIds)
            {
                CueId = cueId;
                ClipIds = clipIds;
            }

            public string CueId { get; }
            public IReadOnlyList<string> ClipIds { get; }
        }

        public static IReadOnlyList<string> FindBelowMinimum(IReadOnlyList<CueGroup> groups, int minimum)
        {
            if (groups == null) throw new ArgumentNullException(nameof(groups));
            if (minimum <= 0) throw new ArgumentException("Minimum must be positive.", nameof(minimum));

            var cueIds = new HashSet<string>(StringComparer.Ordinal);
            var deficient = new List<string>();
            foreach (var group in groups)
            {
                if (group == null) throw new ArgumentException("Cue group cannot be null.", nameof(groups));
                if (string.IsNullOrWhiteSpace(group.CueId) || !cueIds.Add(group.CueId))
                    throw new ArgumentException("Cue IDs must be nonblank and unique.", nameof(groups));
                if (CountClips(group.ClipIds) < minimum) deficient.Add(group.CueId);
            }
            return deficient;
        }

        private static int CountClips(IReadOnlyList<string> clips)
        {
            if (clips == null) throw new ArgumentNullException(nameof(clips));
            var distinct = new HashSet<string>(StringComparer.Ordinal);
            foreach (var clip in clips)
            {
                if (string.IsNullOrWhiteSpace(clip))
                    throw new ArgumentException("Clip IDs must be nonblank.", nameof(clips));
                distinct.Add(clip);
            }
            return distinct.Count;
        }
    }
}
