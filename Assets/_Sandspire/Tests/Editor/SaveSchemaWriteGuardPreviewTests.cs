using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public sealed class SaveSchemaWriteGuardPreviewTests
    {
        [TestCase("2", "2")]
        [TestCase("2147483647", "2147483647")]
        [TestCase("01", "1")]
        public void MatchingVersions_PermitWrite(string stored, string writer)
        {
            Assert.That(SaveSchemaWriteGuardPreview.Evaluate(stored, writer), Is.EqualTo("MayWrite"));
        }

        [TestCase("2", "10")]
        [TestCase("1", "2147483647")]
        public void OlderStoredVersion_RequiresMigration(string stored, string writer)
        {
            Assert.That(SaveSchemaWriteGuardPreview.Evaluate(stored, writer), Is.EqualTo("MigrationRequired"));
        }

        [TestCase("10", "2")]
        [TestCase("2147483647", "1")]
        public void NewerStoredVersion_BlocksWrite(string stored, string writer)
        {
            Assert.That(SaveSchemaWriteGuardPreview.Evaluate(stored, writer), Is.EqualTo("StoredSchemaNewer"));
        }

        [TestCase(null, "2")]
        [TestCase("", "2")]
        [TestCase(" ", "2")]
        [TestCase("abc", "2")]
        [TestCase("1.5", "2")]
        [TestCase("0", "2")]
        [TestCase("-1", "2")]
        [TestCase("2\0", "2")]
        [TestCase("2\0x", "2")]
        [TestCase("2147483648", "2")]
        [TestCase("2", null)]
        [TestCase("2", "")]
        [TestCase("2", " ")]
        [TestCase("2", "abc")]
        [TestCase("2", "1.5")]
        [TestCase("2", "0")]
        [TestCase("2", "-1")]
        [TestCase("2", "2\0")]
        [TestCase("2", "2\0x")]
        [TestCase("2", "2147483648")]
        [TestCase("invalid", "invalid")]
        public void InvalidVersions_BlockWrite(string stored, string writer)
        {
            Assert.That(SaveSchemaWriteGuardPreview.Evaluate(stored, writer), Is.EqualTo("InvalidVersion"));
        }
    }
}
