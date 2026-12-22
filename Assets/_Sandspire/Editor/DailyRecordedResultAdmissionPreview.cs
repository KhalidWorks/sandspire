using Sandspire.Foundation;
using Sandspire.Runs;

namespace Sandspire.Editor
{
    public static class DailyRecordedResultAdmissionPreview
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
            return DailyRecordedResultAdmission.Evaluate(
                rankedAttemptId, hasRecordedResult,
                new DailyRecordedResultAdmission.Candidate(
                    candidate.AttemptId, candidate.IsRanked, candidate.IsConfirmed));
        }
    }
}
