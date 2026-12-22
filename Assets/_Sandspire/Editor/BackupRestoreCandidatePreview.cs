using Sandspire.Infrastructure;

namespace Sandspire.Editor
{
    public static class BackupRestoreCandidatePreview
    {
        public static string Select(bool? primary, bool? recentBackup, bool? emergencyBackup)
        {
            return BackupRestoreCandidate.Select(primary, recentBackup, emergencyBackup).ToString();
        }
    }
}
