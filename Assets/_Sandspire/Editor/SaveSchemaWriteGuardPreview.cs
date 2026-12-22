using Sandspire.Infrastructure;

namespace Sandspire.Editor
{
    public static class SaveSchemaWriteGuardPreview
    {
        public static string Evaluate(string storedVersion, string writerVersion)
        {
            return SaveSchemaWriteGuard.Evaluate(storedVersion, writerVersion).ToString();
        }
    }
}
