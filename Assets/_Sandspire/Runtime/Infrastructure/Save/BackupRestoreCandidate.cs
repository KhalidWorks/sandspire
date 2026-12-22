namespace Sandspire.Infrastructure
{
    public static class BackupRestoreCandidate
    {
        public enum Decision
        {
            None,
            Primary,
            RecentBackup,
            EmergencyBackup
        }

        public static Decision Select(bool? primary, bool? recentBackup, bool? emergencyBackup)
        {
            if (primary == true)
                return Decision.Primary;
            if (recentBackup == true)
                return Decision.RecentBackup;
            if (emergencyBackup == true)
                return Decision.EmergencyBackup;
            return Decision.None;
        }
    }
}
