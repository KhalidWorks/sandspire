using System;
using System.Collections.Generic;

namespace Sandspire.Editor
{
    public static class SceneRenderBudgetAudit
    {
        public enum Scenario { NormalCombat, Boss }
        public enum Metric { VisibleTriangles, DrawCalls, SetPassCalls }
        public enum Reason { Missing, Exceeded }

        public readonly struct Counts
        {
            public readonly int? Triangles, DrawCalls, SetPassCalls;
            public Counts(int? triangles, int? drawCalls, int? setPassCalls)
            {
                Triangles = triangles; DrawCalls = drawCalls; SetPassCalls = setPassCalls;
            }
        }

        public readonly struct Sample
        {
            public readonly string Id;
            public readonly Scenario Scenario;
            public readonly Counts Counts;
            public Sample(string id, Scenario scenario, Counts counts)
            {
                Id = id; Scenario = scenario; Counts = counts;
            }
        }

        public readonly struct Finding
        {
            public readonly string SampleId;
            public readonly Scenario Scenario;
            public readonly Metric Metric;
            public readonly Reason Reason;
            public readonly int? Count, Ceiling;
            public Finding(Sample sample, Metric metric, int? count, int? ceiling)
            {
                SampleId = sample.Id; Scenario = sample.Scenario; Metric = metric;
                Reason = count.HasValue
                    ? SceneRenderBudgetAudit.Reason.Exceeded : SceneRenderBudgetAudit.Reason.Missing;
                Count = count; Ceiling = ceiling;
            }
        }

        public static IReadOnlyList<Finding> Audit(IReadOnlyList<Sample> samples, Counts normal, Counts boss)
        {
            if (samples == null) throw new ArgumentException("Samples are required.");
            ValidateCeilings(normal);
            ValidateCeilings(boss);
            var findings = new List<Finding>();
            foreach (var sample in samples)
            {
                if (string.IsNullOrWhiteSpace(sample.Id)) throw new ArgumentException("Sample ID is required.");
                if (sample.Scenario != Scenario.NormalCombat && sample.Scenario != Scenario.Boss)
                    throw new ArgumentException("Unsupported scenario.");
                var limits = sample.Scenario == Scenario.NormalCombat ? normal : boss;
                Check(findings, sample, Metric.VisibleTriangles, limits.Triangles.Value);
                Check(findings, sample, Metric.DrawCalls, limits.DrawCalls.Value);
                Check(findings, sample, Metric.SetPassCalls, limits.SetPassCalls.Value);
            }
            return findings;
        }

        private static void ValidateCeilings(Counts counts)
        {
            if (!counts.Triangles.HasValue || !counts.DrawCalls.HasValue || !counts.SetPassCalls.HasValue)
                throw new ArgumentException("All ceilings are required.");
            if (counts.Triangles.Value < 0 || counts.DrawCalls.Value < 0 || counts.SetPassCalls.Value < 0)
                throw new ArgumentException("Ceilings must be nonnegative.");
        }

        private static void Check(List<Finding> findings, Sample sample, Metric metric, int ceiling)
        {
            int? count = metric == Metric.VisibleTriangles ? sample.Counts.Triangles :
                metric == Metric.DrawCalls ? sample.Counts.DrawCalls : sample.Counts.SetPassCalls;
            if (!count.HasValue)
                findings.Add(new Finding(sample, metric, null, null));
            else if (count.Value < 0)
                throw new ArgumentException("Measurements must be nonnegative.");
            else if (count.Value > ceiling)
                findings.Add(new Finding(sample, metric, count, ceiling));
        }
    }
}
