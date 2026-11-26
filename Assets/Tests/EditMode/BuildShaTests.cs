using NUnit.Framework;
using Sandspire.Core;

namespace Sandspire.Tests.EditMode
{

public sealed class BuildShaTests
{
    [TestCase("0123456789abcdef0123456789abcdef01234567", true)]
    [TestCase("0123456789abcdef0123456789abcdef0123456A", false)]
    [TestCase("0123456789abcdef0123456789abcdef0123456g", false)]
    [TestCase("0123456789abcdef0123456789abcdef0123456", false)]
    [TestCase("", false)]
    [TestCase(null, false)]
    public void IsValid_ChecksLowercaseFortyCharacterHex(string value, bool expected)
    {
        Assert.That(BuildSha.IsValid(value), Is.EqualTo(expected));
    }
}
}
