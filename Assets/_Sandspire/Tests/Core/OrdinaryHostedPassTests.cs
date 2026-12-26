using NUnit.Framework;

namespace Sandspire.Tests.EditMode
{
    public sealed class OrdinaryHostedPassTests
    {
        [Test]
        public void HostedFixture()
        {
            Assert.That(true, Is.True, "PR-005G ordinary hosted fixture");
        }
    }
}
