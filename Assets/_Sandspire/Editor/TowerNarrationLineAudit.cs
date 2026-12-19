using System;
using System.Collections.Generic;
using System.Linq;
using Sandspire.Foundation;

namespace Sandspire.Editor
{
    public static class TowerNarrationLineAudit
    {
        public readonly struct NarrationCue
        {
            public bool Spoken { get; }
            public string Subtitle { get; }
            public NarrationCue(bool spoken, string subtitle) { Spoken = spoken; Subtitle = subtitle; }
        }

        public sealed class NarrationCueGroup
        {
            public ContentId TowerId { get; }
            public string Locale { get; }
            public IReadOnlyList<NarrationCue> Cues { get; }
            public NarrationCueGroup(ContentId towerId, string locale, IReadOnlyList<NarrationCue> cues)
            {
                TowerId = towerId;
                Locale = locale;
                Cues = cues;
            }
        }

        public readonly struct NarrationLineFinding
        {
            public ContentId TowerId { get; }
            public string Locale { get; }
            public int SpokenLineCount { get; }
            public NarrationLineFinding(ContentId towerId, string locale, int spokenLineCount)
            {
                TowerId = towerId;
                Locale = locale;
                SpokenLineCount = spokenLineCount;
            }
        }

        public static IReadOnlyList<NarrationLineFinding> Audit(IReadOnlyList<NarrationCueGroup> groups)
        {
            return groups.GroupBy(group => (group.TowerId, group.Locale))
                .Select(group => new NarrationLineFinding(group.Key.TowerId, group.Key.Locale,
                    group.Sum(item => item.Cues.Count(cue => cue.Spoken))))
                .Where(finding => finding.SpokenLineCount > 2)
                .OrderBy(finding => finding.TowerId)
                .ThenBy(finding => finding.Locale, StringComparer.Ordinal)
                .ToArray();
        }
    }
}
