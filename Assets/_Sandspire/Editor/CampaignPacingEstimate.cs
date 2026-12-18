using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Sandspire.Editor
{
    public sealed class CampaignPacingEstimate
    {
        public enum TargetPosition { Below, Within, Above }

        public readonly struct Prefix
        {
            public Prefix(int attempts, TimeSpan playtime)
            {
                Attempts = attempts;
                Playtime = playtime;
            }

            public int Attempts { get; }
            public TimeSpan Playtime { get; }
        }

        private CampaignPacingEstimate(Prefix[] prefixes, TargetPosition position)
        {
            Prefixes = Array.AsReadOnly(prefixes);
            Position = position;
        }

        public ReadOnlyCollection<Prefix> Prefixes { get; }
        public int TotalAttempts => Prefixes[Prefixes.Count - 1].Attempts;
        public TimeSpan TotalPlaytime => Prefixes[Prefixes.Count - 1].Playtime;
        public TargetPosition Position { get; }

        private static void Validate(
            IReadOnlyList<int> attempts, TimeSpan perAttempt, TimeSpan lower, TimeSpan upper)
        {
            if (attempts == null) throw new ArgumentNullException(nameof(attempts));
            if (attempts.Count == 0) throw new ArgumentException("Schedule must not be empty.", nameof(attempts));
            if (perAttempt <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(perAttempt));
            if (lower <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(lower));
            if (upper <= TimeSpan.Zero || upper < lower) throw new ArgumentOutOfRangeException(nameof(upper));

        }

        public static CampaignPacingEstimate Calculate(
            IReadOnlyList<int> attempts, TimeSpan perAttempt, TimeSpan lower, TimeSpan upper)
        {
            Validate(attempts, perAttempt, lower, upper);

            var prefixes = new Prefix[attempts.Count];
            int total = 0;
            for (int i = 0; i < prefixes.Length; i++)
            {
                if (attempts[i] <= 0) throw new ArgumentOutOfRangeException(nameof(attempts));
                total = checked(total + attempts[i]);
                var duration = TimeSpan.FromTicks(checked(perAttempt.Ticks * total));
                prefixes[i] = new Prefix(total, duration);
            }

            TimeSpan final = prefixes[prefixes.Length - 1].Playtime;
            var position = final < lower ? TargetPosition.Below :
                final > upper ? TargetPosition.Above : TargetPosition.Within;
            return new CampaignPacingEstimate(prefixes, position);
        }
    }
}
