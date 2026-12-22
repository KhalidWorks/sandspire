using NUnit.Framework;
using Sandspire.Editor;
using Sandspire.Foundation;

namespace Sandspire.Tests.Editor
{
    public sealed class DailyRecordedResultAdmissionPreviewTests
    {
        [Test]
        public void ConfirmedMatchingRankedResult_WithNoRecord_IsAdmitted()
        {
            var id = new RunId("attempt");
            Assert.That(DailyRecordedResultAdmissionPreview.Evaluate(id, false, Candidate(id, true, true)), Is.True);
        }

        [Test]
        public void UnconfirmedMatchingRankedResult_IsDenied()
        {
            var id = new RunId("attempt");
            Assert.That(DailyRecordedResultAdmissionPreview.Evaluate(id, false, Candidate(id, true, false)), Is.False);
        }

        [Test]
        public void ConfirmedPracticeResult_IsDenied()
        {
            var id = new RunId("attempt");
            Assert.That(DailyRecordedResultAdmissionPreview.Evaluate(id, false, Candidate(id, false, true)), Is.False);
        }

        [TestCase("other")]
        [TestCase("Attempt")]
        public void MismatchedAttemptIds_AreDenied(string candidateId)
        {
            var candidate = Candidate(new RunId(candidateId), true, true);
            Assert.That(DailyRecordedResultAdmissionPreview.Evaluate(new RunId("attempt"), false, candidate), Is.False);
        }

        [Test]
        public void MissingOrInvalidAttemptIds_AreDenied()
        {
            var id = new RunId("attempt");
            var valid = Candidate(id, true, true);
            var invalid = Candidate(default, true, true);
            Assert.That(DailyRecordedResultAdmissionPreview.Evaluate(null, false, valid), Is.False);
            Assert.That(DailyRecordedResultAdmissionPreview.Evaluate(default(RunId), false, valid), Is.False);
            Assert.That(DailyRecordedResultAdmissionPreview.Evaluate(id, false, invalid), Is.False);
            Assert.That(DailyRecordedResultAdmissionPreview.Evaluate(default(RunId), false, invalid), Is.False);
        }

        [Test]
        public void ExistingRecord_BlocksReplacement()
        {
            var id = new RunId("attempt");
            Assert.That(DailyRecordedResultAdmissionPreview.Evaluate(id, true, Candidate(id, true, true)), Is.False);
        }

        private static DailyRecordedResultAdmissionPreview.Candidate Candidate(RunId id, bool ranked, bool confirmed)
        {
            return new DailyRecordedResultAdmissionPreview.Candidate(id, ranked, confirmed);
        }
    }
}
