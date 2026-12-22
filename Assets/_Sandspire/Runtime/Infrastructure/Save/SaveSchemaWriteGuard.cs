using System.Globalization;

namespace Sandspire.Infrastructure
{
    public static class SaveSchemaWriteGuard
    {
        public enum Decision
        {
            InvalidVersion,
            MayWrite,
            MigrationRequired,
            StoredSchemaNewer
        }

        public static Decision Evaluate(string storedVersion, string writerVersion)
        {
            if (!TryVersion(storedVersion, out var stored) || !TryVersion(writerVersion, out var writer))
                return Decision.InvalidVersion;
            if (stored == writer)
                return Decision.MayWrite;
            return stored < writer ? Decision.MigrationRequired : Decision.StoredSchemaNewer;
        }

        private static bool TryVersion(string value, out int version)
        {
            version = 0;
            return value != null && value.IndexOf('\0') < 0 &&
                int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out version) && version > 0;
        }
    }
}
