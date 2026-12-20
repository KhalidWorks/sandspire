using System;
using System.Collections.Generic;

namespace Sandspire.Editor
{
    public static class DeviceScenarioCoverageAudit
    {
        public enum Scenario { TowerTransitions, MenuCycles, LanguageSwitches, Resumes }

        public sealed class Session
        {
            public string DeviceId { get; set; }
            public bool IsPhysical { get; set; }
            public int TowerTransitions { get; set; }
            public int MenuCycles { get; set; }
            public int LanguageSwitches { get; set; }
            public int Resumes { get; set; }
        }

        public sealed class Finding
        {
            public string DeviceId { get; internal set; }
            public Scenario Scenario { get; internal set; }
            public long Observed { get; internal set; }
            public int Required { get; internal set; }
            public long Missing => Required - Observed;
        }

        public static IReadOnlyList<Finding> Audit(IReadOnlyList<Session> sessions)
        {
            var totals = new SortedDictionary<string, long[]>(StringComparer.Ordinal);
            foreach (var session in sessions)
            {
                if (!session.IsPhysical) continue;
                if (!totals.TryGetValue(session.DeviceId, out var counts))
                {
                    counts = new long[4];
                    totals.Add(session.DeviceId, counts);
                }
                counts[0] += session.TowerTransitions;
                counts[1] += session.MenuCycles;
                counts[2] += session.LanguageSwitches;
                counts[3] += session.Resumes;
            }
            var findings = new List<Finding>();
            var minima = new[] { 10, 30, 5, 10 };
            foreach (var device in totals)
            {
                for (var i = 0; i < minima.Length; i++)
                {
                    if (device.Value[i] < minima[i])
                        findings.Add(new Finding { DeviceId = device.Key, Scenario = (Scenario)i,
                            Observed = device.Value[i], Required = minima[i] });
                }
            }
            return findings;
        }
    }
}
