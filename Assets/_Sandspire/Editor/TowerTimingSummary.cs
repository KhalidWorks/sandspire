using System;
using System.Collections.Generic;

namespace Sandspire.Editor
{
    public static class TowerTimingSummary
    {
        public enum Outcome { Completed, Failed }

        public readonly struct Sample
        {
            public Outcome Outcome { get; }
            public double ElapsedSeconds { get; }
            public double? NoninteractiveSeconds { get; }

            public Sample(Outcome outcome, double elapsedSeconds, double? noninteractiveSeconds = null)
            {
                Outcome = outcome;
                ElapsedSeconds = elapsedSeconds;
                NoninteractiveSeconds = noninteractiveSeconds;
            }
        }

        public readonly struct Group
        {
            public int Count { get; }
            public double? Median { get; }

            internal Group(int count, double? median) { Count = count; Median = median; }
        }

        public readonly struct Result
        {
            public Group Completed { get; }
            public Group Failed { get; }
            public Group Noninteractive { get; }

            internal Result(Group completed, Group failed, Group noninteractive)
            {
                Completed = completed;
                Failed = failed;
                Noninteractive = noninteractive;
            }
        }

        public static Result Calculate(IReadOnlyList<Sample> samples)
        {
            if (samples == null) throw new ArgumentNullException(nameof(samples));
            var completed = new List<double>();
            var failed = new List<double>();
            var noninteractive = new List<double>();
            foreach (var sample in samples)
            {
                Validate(sample);
                (sample.Outcome == Outcome.Completed ? completed : failed).Add(sample.ElapsedSeconds);
                if (sample.NoninteractiveSeconds.HasValue) noninteractive.Add(sample.NoninteractiveSeconds.Value);
            }
            return new Result(Summarize(completed), Summarize(failed), Summarize(noninteractive));
        }

        private static void Validate(Sample sample)
        {
            if (sample.Outcome != Outcome.Completed && sample.Outcome != Outcome.Failed)
                throw new ArgumentOutOfRangeException(nameof(sample), "Unsupported outcome.");
            ValidateDuration(sample.ElapsedSeconds);
            if (!sample.NoninteractiveSeconds.HasValue) return;
            double value = sample.NoninteractiveSeconds.Value;
            ValidateDuration(value);
            if (value > sample.ElapsedSeconds)
                throw new ArgumentOutOfRangeException(nameof(sample), "Noninteractive time exceeds elapsed time.");
        }

        private static void ValidateDuration(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0)
                throw new ArgumentOutOfRangeException(nameof(value), "Duration must be finite and nonnegative.");
        }

        private static Group Summarize(List<double> values)
        {
            int count = values.Count;
            if (count == 0) return new Group(0, null);
            values.Sort();
            int middle = count / 2;
            double median = count % 2 == 1 ? values[middle] :
                values[middle - 1] + (values[middle] - values[middle - 1]) / 2;
            return new Group(count, median);
        }
    }
}
