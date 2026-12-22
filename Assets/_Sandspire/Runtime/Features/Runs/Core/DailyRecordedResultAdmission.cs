using Sandspire.Foundation;

namespace Sandspire.Runs
{
    public static class DailyRecordedResultAdmission
    {
        public readonly struct Candidate
        {
            public RunId AttemptId { get; }
            public bool IsRanked { get; }
            public bool IsConfirmed { get; }

            public Candidate(RunId attemptId, bool isRanked, bool isConfirmed)
            {
                AttemptId = attemptId;
                IsRanked = isRanked;
                IsConfirmed = isConfirmed;
            }
        }

        public static bool Evaluate(RunId? rankedAttemptId, bool hasRecordedResult, Candidate candidate)
        {
            return !hasRecordedResult && rankedAttemptId.HasValue && rankedAttemptId.Value.IsValid
                && candidate.AttemptId.IsValid && candidate.IsRanked && candidate.IsConfirmed
                && rankedAttemptId.Value.Equals(candidate.AttemptId);
        }
    }
}
