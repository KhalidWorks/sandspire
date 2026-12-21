using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public sealed class HomePrimaryActionPreviewTests
    {
        [Test]
        public void ResumableAttemptSupplied_ReturnsResumeWithAttemptId()
        {
            var result = HomePrimaryActionPreview.Evaluate("attempt-42", "T03");

            Assert.That(result.Action, Is.EqualTo("Resume"));
            Assert.That(result.TargetId, Is.EqualTo("attempt-42"));
        }

        [Test]
        public void NoResumableAttempt_ReturnsStartTowerWithLastAvailableTowerId()
        {
            var result = HomePrimaryActionPreview.Evaluate(null, "T04");

            Assert.That(result.Action, Is.EqualTo("Start Tower"));
            Assert.That(result.TargetId, Is.EqualTo("T04"));
        }
    }
}
