using System;
using System.Collections.Generic;

namespace Sandspire.Editor
{
    public static class CombatHapticSpacingAudit
    {
        public sealed class Capture
        {
            public Capture(string identity, IReadOnlyList<TimeSpan> emissions)
            {
                Identity = identity ?? throw new ArgumentNullException(nameof(identity));
                Emissions = emissions ?? throw new ArgumentNullException(nameof(emissions));
            }

            public string Identity { get; }
            public IReadOnlyList<TimeSpan> Emissions { get; }
        }

        public readonly struct Finding
        {
            public Finding(string identity, TimeSpan previous, TimeSpan current)
            {
                Identity = identity;
                Previous = previous;
                Current = current;
            }

            public string Identity { get; }
            public TimeSpan Previous { get; }
            public TimeSpan Current { get; }
            public TimeSpan Gap => Current - Previous;
        }

        public static IReadOnlyList<Finding> Audit(IReadOnlyList<Capture> captures)
        {
            if (captures == null) throw new ArgumentNullException(nameof(captures));
            var findings = new List<Finding>();
            foreach (var capture in captures)
            {
                if (capture == null) throw new ArgumentException("Capture cannot be null.", nameof(captures));
                AuditCapture(capture, findings);
            }
            return findings;
        }

        private static void AuditCapture(Capture capture, List<Finding> findings)
        {
            var emissions = capture.Emissions;
            for (var i = 0; i < emissions.Count; i++)
            {
                var current = emissions[i];
                if (current < TimeSpan.Zero)
                    throw new ArgumentException("Timestamps must be nonnegative.", nameof(capture));
                if (i == 0) continue;
                var previous = emissions[i - 1];
                if (current < previous)
                    throw new ArgumentException("Timestamps must be in emission order.", nameof(capture));
                if (current - previous < TimeSpan.FromMilliseconds(50))
                    findings.Add(new Finding(capture.Identity, previous, current));
            }
        }
    }
}
