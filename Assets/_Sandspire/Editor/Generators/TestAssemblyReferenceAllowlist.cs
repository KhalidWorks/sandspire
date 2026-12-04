namespace Sandspire.Editor.Generators
{

// Each entry records source, target, consuming row, and that row's shared source-line quota.
internal static class TestAssemblyReferenceAllowlist
{
    internal static readonly string[] Entries =
    {
        "Sandspire.Tests.Core|Sandspire.Foundation|PR-006EAA|35",
        "Sandspire.Tests.PlayMode|Sandspire.Foundation|PR-006EAA|35",
        "Sandspire.Tests.PlayMode|Sandspire.Gameplay.Unity|PR-006EAA|35",
        "Sandspire.Tests.Editor|Sandspire.Foundation|PR-006EAA|35",
        "Sandspire.Tests.Editor|Sandspire.Editor|PR-006EAA|35",
    };
}
}
