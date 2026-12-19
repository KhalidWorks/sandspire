using System.Collections.Generic;

namespace Sandspire.Editor
{
    public static class NarrationClipDurationAudit
    {
        public readonly struct Clip
        {
            public Clip(string id, string role, double durationSeconds)
            {
                Id = id;
                Role = role;
                DurationSeconds = durationSeconds;
            }

            public string Id { get; }
            public string Role { get; }
            public double DurationSeconds { get; }
        }

        public readonly struct Bounds
        {
            public Bounds(double minimumSeconds, double maximumSeconds)
            {
                MinimumSeconds = minimumSeconds;
                MaximumSeconds = maximumSeconds;
            }

            public double MinimumSeconds { get; }
            public double MaximumSeconds { get; }
        }

        public enum Reason
        {
            OutOfRange,
            MissingRoleBounds
        }

        public readonly struct Finding
        {
            public Finding(string id, string role, Reason reason)
            {
                Id = id;
                Role = role;
                Reason = reason;
            }

            public string Id { get; }
            public string Role { get; }
            public Reason Reason { get; }
        }

        public static IReadOnlyList<Finding> Audit(
            IReadOnlyList<Clip> clips, IReadOnlyDictionary<string, Bounds> roleBounds)
        {
            var findings = new List<Finding>();
            for (int i = 0; i < clips.Count; i++)
            {
                Clip clip = clips[i];
                if (!roleBounds.TryGetValue(clip.Role, out Bounds bounds))
                {
                    findings.Add(new Finding(clip.Id, clip.Role, Reason.MissingRoleBounds));
                }
                else if (clip.DurationSeconds < bounds.MinimumSeconds || clip.DurationSeconds > bounds.MaximumSeconds)
                {
                    findings.Add(new Finding(clip.Id, clip.Role, Reason.OutOfRange));
                }
            }

            return findings;
        }
    }
}
