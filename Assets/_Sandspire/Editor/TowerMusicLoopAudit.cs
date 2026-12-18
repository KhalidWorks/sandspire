using System;
using System.Collections.Generic;

namespace Sandspire.Editor
{
    public static class TowerMusicLoopAudit
    {
        public enum Role { Exploration, Combat, Intensity }

        public readonly struct Stem
        {
            public Role Role { get; }
            public int Samples { get; }
            public int SampleRate { get; }

            public Stem(Role role, int samples, int sampleRate)
            {
                Role = role;
                Samples = samples;
                SampleRate = sampleRate;
            }
        }

        public readonly struct Mismatch
        {
            public Stem First { get; }
            public Stem Second { get; }

            public Mismatch(Stem first, Stem second)
            {
                First = first;
                Second = second;
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<Role> MissingRoles { get; }
            public IReadOnlyList<Mismatch> Mismatches { get; }

            internal Report(List<Role> missing, List<Mismatch> mismatches)
            {
                MissingRoles = missing.AsReadOnly();
                Mismatches = mismatches.AsReadOnly();
            }
        }

        public static Report Audit(IReadOnlyList<Stem> stems)
        {
            if (stems == null) throw new ArgumentNullException(nameof(stems));
            var ordered = new Stem[3];
            var present = new bool[3];
            Populate(stems, ordered, present);
            return CreateReport(ordered, present);
        }

        private static void Populate(IReadOnlyList<Stem> stems, Stem[] ordered, bool[] present)
        {
            for (int i = 0; i < stems.Count; i++)
            {
                Stem stem = stems[i];
                int role = (int)stem.Role;
                if (role < 0 || role >= ordered.Length || stem.Samples <= 0 || stem.SampleRate <= 0)
                    throw new ArgumentException("Invalid stem metadata.", nameof(stems));
                if (present[role]) throw new ArgumentException("Duplicate stem role.", nameof(stems));
                ordered[role] = stem;
                present[role] = true;
            }
        }

        private static Report CreateReport(Stem[] ordered, bool[] present)
        {
            var missing = new List<Role>();
            var mismatches = new List<Mismatch>();
            for (int first = 0; first < ordered.Length; first++)
            {
                if (!present[first])
                {
                    missing.Add((Role)first);
                    continue;
                }
                for (int second = first + 1; second < ordered.Length; second++)
                    if (present[second] && DifferentDuration(ordered[first], ordered[second]))
                        mismatches.Add(new Mismatch(ordered[first], ordered[second]));
            }
            return new Report(missing, mismatches);
        }

        private static bool DifferentDuration(Stem first, Stem second)
        {
            return (long)first.Samples * second.SampleRate != (long)second.Samples * first.SampleRate;
        }
    }
}
