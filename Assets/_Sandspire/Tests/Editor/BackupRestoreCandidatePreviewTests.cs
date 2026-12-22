using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public sealed class BackupRestoreCandidatePreviewTests
    {
        [Test]
        public void UsablePrimary_WinsOverUsableBackups()
        {
            Assert.That(BackupRestoreCandidatePreview.Select(true, true, true), Is.EqualTo("Primary"));
        }

        [TestCase(false, true, true)]
        [TestCase(null, true, true)]
        public void UnusablePrimary_SelectsRecentBackup(bool? primary, bool? recent, bool? emergency)
        {
            Assert.That(BackupRestoreCandidatePreview.Select(primary, recent, emergency), Is.EqualTo("RecentBackup"));
        }

        [TestCase(false, false, true)]
        [TestCase(false, null, true)]
        [TestCase(null, false, true)]
        [TestCase(null, null, true)]
        public void UnusablePrimaryAndRecentBackup_SelectEmergencyBackup(bool? primary, bool? recent, bool? emergency)
        {
            Assert.That(BackupRestoreCandidatePreview.Select(primary, recent, emergency),
                Is.EqualTo("EmergencyBackup"));
        }

        [TestCase(false, false, false)]
        [TestCase(false, false, null)]
        [TestCase(false, null, false)]
        [TestCase(false, null, null)]
        [TestCase(null, false, false)]
        [TestCase(null, false, null)]
        [TestCase(null, null, false)]
        [TestCase(null, null, null)]
        public void NoUsableSlots_ReturnsNone(bool? primary, bool? recent, bool? emergency)
        {
            Assert.That(BackupRestoreCandidatePreview.Select(primary, recent, emergency), Is.EqualTo("None"));
        }
    }
}
