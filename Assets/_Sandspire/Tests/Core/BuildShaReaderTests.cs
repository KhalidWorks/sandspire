using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;
using Sandspire.Gameplay.Unity.Build;

namespace Sandspire.Tests.Core
{
    public sealed class BuildShaReaderTests
    {
        private const string Sha = "0123456789abcdef0123456789abcdef01234567";

        [TestCase(Sha + "\r\n", BuildShaStatus.Available, Sha)]
        [TestCase(null, BuildShaStatus.Missing, null)]
        [TestCase("", BuildShaStatus.Invalid, null)]
        [TestCase("invalid-stamp", BuildShaStatus.Invalid, null)]
        public async Task ClassifiesStamp(string value, BuildShaStatus status, string sha)
        {
            var result = await BuildShaReader.ReadAsync(() => Task.FromResult(value));
            Assert.That(result.Status, Is.EqualTo(status));
            Assert.That(result.Sha, Is.EqualTo(sha));
        }

        [Test]
        public async Task ReportsReadFailure()
        {
            var result = await BuildShaReader.ReadAsync(() => Task.FromException<string>(new IOException()));
            Assert.That(result.Status, Is.EqualTo(BuildShaStatus.Unreadable));
            Assert.That(result.Sha, Is.Null);
        }
    }
}
