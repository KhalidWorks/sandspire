using System;
using System.Collections.Generic;

namespace Sandspire.Editor
{
    public static class BossTimingAudit
    {
        public enum Tier { Early, Advanced }
        public enum TelegraphClass { Normal, Strong }
        public enum Rule { Telegraph, Exposure, Intro }
        public enum Severity { Error, Warning }

        public sealed class Entry
        {
            public string Id { get; }
            public TelegraphClass Class { get; }
            public TimeSpan Telegraph { get; }
            public TimeSpan Exposure { get; }
            public TimeSpan Intro { get; }

            public Entry(string id, TelegraphClass classification,
                (TimeSpan Telegraph, TimeSpan Exposure, TimeSpan Intro) timing)
            {
                Id = id;
                Class = classification;
                Telegraph = timing.Telegraph;
                Exposure = timing.Exposure;
                Intro = timing.Intro;
            }
        }

        public sealed class Finding
        {
            public string BossId { get; }
            public string EntryId { get; }
            public Rule Rule { get; }
            public Severity Severity { get; }
            public TimeSpan Actual { get; }
            public TimeSpan Threshold { get; }
            public TimeSpan TierTarget { get; }

            internal Finding(string bossId, Entry entry, (Rule Rule, Severity Severity) diagnosis,
                (TimeSpan Actual, TimeSpan Threshold, TimeSpan TierTarget) timing)
            {
                BossId = bossId;
                EntryId = entry.Id;
                Rule = diagnosis.Rule;
                Severity = diagnosis.Severity;
                Actual = timing.Actual;
                Threshold = timing.Threshold;
                TierTarget = timing.TierTarget;
            }
        }

        public static IReadOnlyList<Finding> Audit(string bossId, Tier tier, IReadOnlyList<Entry> entries)
        {
            if (string.IsNullOrWhiteSpace(bossId)) throw new ArgumentException("Boss ID is required.", nameof(bossId));
            if (entries == null) throw new ArgumentNullException(nameof(entries));
            if (tier != Tier.Early && tier != Tier.Advanced) throw new ArgumentOutOfRangeException(nameof(tier));
            var findings = new List<Finding>();
            var target = TimeSpan.FromMilliseconds(tier == Tier.Early ? 2000 : 1500);
            foreach (var entry in entries)
            {
                Validate(entry);
                CheckEntry(findings, bossId, entry, target);
            }
            return findings.AsReadOnly();
        }

        private static void Validate(Entry entry)
        {
            if (entry == null) throw new ArgumentException("Timing entry is required.");
            if (string.IsNullOrWhiteSpace(entry.Id)) throw new ArgumentException("Entry ID is required.");
            if (entry.Class != TelegraphClass.Normal && entry.Class != TelegraphClass.Strong)
                throw new ArgumentOutOfRangeException(nameof(entry.Class));
            if (entry.Telegraph < TimeSpan.Zero || entry.Exposure < TimeSpan.Zero || entry.Intro < TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(entry), "Durations cannot be negative.");
        }

        private static void CheckEntry(List<Finding> findings, string bossId, Entry entry, TimeSpan target)
        {
            var telegraph = TimeSpan.FromMilliseconds(entry.Class == TelegraphClass.Normal ? 700 : 1000);
            var floor = TimeSpan.FromSeconds(1);
            var ceiling = TimeSpan.FromSeconds(3);
            if (entry.Telegraph < telegraph)
                findings.Add(new Finding(bossId, entry, (Rule.Telegraph, Severity.Error),
                    (entry.Telegraph, telegraph, target)));
            if (entry.Exposure < floor)
                findings.Add(new Finding(bossId, entry, (Rule.Exposure, Severity.Error),
                    (entry.Exposure, floor, target)));
            else if (entry.Exposure < target)
                findings.Add(new Finding(bossId, entry, (Rule.Exposure, Severity.Warning),
                    (entry.Exposure, target, target)));
            if (entry.Intro >= ceiling)
                findings.Add(new Finding(bossId, entry, (Rule.Intro, Severity.Error),
                    (entry.Intro, ceiling, target)));
        }
    }
}
