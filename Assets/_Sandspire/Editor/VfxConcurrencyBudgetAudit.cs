using System;
using System.Collections.Generic;

namespace Sandspire.Editor
{
    public static class VfxConcurrencyBudgetAudit
    {
        public enum Tier { Normal, Boss }
        public enum Metric { Particles, Shatters, LargeSmoke }
        public enum Reason { Missing, Exceeded }

        public readonly struct Counts
        {
            public readonly int? Particles, Shatters, LargeSmoke;
            public Counts(int? particles, int? shatters, int? largeSmoke)
            {
                Particles = particles; Shatters = shatters; LargeSmoke = largeSmoke;
            }
        }
        public readonly struct Encounter
        {
            public readonly string Id;
            public readonly Tier Tier;
            public readonly Counts Peaks;
            public Encounter(string id, Tier tier, Counts peaks) { Id = id; Tier = tier; Peaks = peaks; }
        }
        public readonly struct Finding
        {
            public readonly string Id;
            public readonly Tier Tier;
            public readonly Metric Metric;
            public readonly Reason Reason;
            public readonly int Cap;
            public readonly int? Observed;
            public Finding(Encounter encounter, Metric metric, Reason reason, (int cap, int? observed) data)
            {
                Id = encounter.Id; Tier = encounter.Tier; Metric = metric;
                Reason = reason; Cap = data.cap; Observed = data.observed;
            }
        }
        public static IReadOnlyList<Finding> Audit(IReadOnlyList<Encounter> encounters, Counts normal, Counts boss)
        {
            ValidateCaps(normal);
            ValidateCaps(boss);
            var findings = new List<Finding>();
            foreach (var encounter in encounters)
            {
                if (encounter.Tier != Tier.Normal && encounter.Tier != Tier.Boss)
                    throw new ArgumentOutOfRangeException(nameof(encounters));
                var caps = encounter.Tier == Tier.Normal ? normal : boss;
                Check(findings, encounter, Metric.Particles, caps.Particles.Value);
                Check(findings, encounter, Metric.Shatters, caps.Shatters.Value);
                Check(findings, encounter, Metric.LargeSmoke, caps.LargeSmoke.Value);
            }
            return findings;
        }
        private static void ValidateCaps(Counts caps)
        {
            ValidateCap(caps.Particles); ValidateCap(caps.Shatters); ValidateCap(caps.LargeSmoke);
        }
        private static void ValidateCap(int? cap)
        {
            if (!cap.HasValue || cap.Value < 0) throw new ArgumentOutOfRangeException(nameof(cap));
        }
        private static void Check(List<Finding> findings, Encounter encounter, Metric metric, int cap)
        {
            var value = metric == Metric.Particles ? encounter.Peaks.Particles :
                metric == Metric.Shatters ? encounter.Peaks.Shatters : encounter.Peaks.LargeSmoke;
            if (value.HasValue && value.Value < 0) throw new ArgumentOutOfRangeException(nameof(encounter));
            if (!value.HasValue) findings.Add(new Finding(encounter, metric, Reason.Missing, (cap, value)));
            else if (value.Value > cap) findings.Add(new Finding(encounter, metric, Reason.Exceeded, (cap, value)));
        }
    }
}
