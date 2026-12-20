using NUnit.Framework;
using Audit = Sandspire.Editor.ReleaseReportTestStatusAudit;

namespace Sandspire.Tests.Editor
{
    public sealed class ReleaseReportTestStatusAuditTests
    {
        [Test]
        public void PassReport_AllRequiredSuitesPassed_ReturnsNoFindings()
        {
            var findings = Audit.Audit(Audit.ReportStatus.Pass, Audit.Result.Pass, Audit.Result.Pass);
            Assert.That(findings, Is.Empty);
        }

        [TestCase(null, Audit.Result.Pass, Audit.Suite.EditMode)]
        [TestCase(Audit.Result.Pass, null, Audit.Suite.PlayMode)]
        [TestCase(null, null, Audit.Suite.EditMode)]
        public void PassReport_RequiredSuiteAbsent_FlagsMissingSuite(
            Audit.Result? edit, Audit.Result? play, Audit.Suite first)
        {
            var findings = Audit.Audit(Audit.ReportStatus.Pass, edit, play);
            Assert.That(findings.Count, Is.EqualTo(edit == null && play == null ? 2 : 1));
            Assert.That(findings[0].Suite, Is.EqualTo(first));
            Assert.That(findings[0].Reason, Is.EqualTo(Audit.Reason.Missing));
            if (findings.Count == 2)
            {
                Assert.That(findings[1].Suite, Is.EqualTo(Audit.Suite.PlayMode));
                Assert.That(findings[1].Reason, Is.EqualTo(Audit.Reason.Missing));
            }
        }

        [TestCase(Audit.Result.NotRun, Audit.Result.Pass, Audit.Suite.EditMode)]
        [TestCase(Audit.Result.Pass, Audit.Result.NotRun, Audit.Suite.PlayMode)]
        public void PassReport_RequiredSuiteNotRun_FlagsNotRunSuite(
            Audit.Result edit, Audit.Result play, Audit.Suite suite)
        {
            var findings = Audit.Audit(Audit.ReportStatus.Pass, edit, play);
            Assert.That(findings.Count, Is.EqualTo(1));
            Assert.That(findings[0].Suite, Is.EqualTo(suite));
            Assert.That(findings[0].Reason, Is.EqualTo(Audit.Reason.NotRun));
        }

        [TestCase(Audit.Result.Fail, Audit.Result.Pass, Audit.Suite.EditMode)]
        [TestCase(Audit.Result.Pass, Audit.Result.Fail, Audit.Suite.PlayMode)]
        public void PassReport_RequiredSuiteFailed_FlagsFailedSuite(
            Audit.Result edit, Audit.Result play, Audit.Suite suite)
        {
            var findings = Audit.Audit(Audit.ReportStatus.Pass, edit, play);
            Assert.That(findings.Count, Is.EqualTo(1));
            Assert.That(findings[0].Suite, Is.EqualTo(suite));
            Assert.That(findings[0].Reason, Is.EqualTo(Audit.Reason.Failed));
        }

        [TestCase(Audit.ReportStatus.Blocked)]
        [TestCase(Audit.ReportStatus.Incomplete)]
        public void NonPassReport_IncompleteSuiteResults_ReturnsNoFindings(Audit.ReportStatus status)
        {
            var findings = Audit.Audit(status, null, Audit.Result.Fail);
            Assert.That(findings, Is.Empty);
        }
    }
}
