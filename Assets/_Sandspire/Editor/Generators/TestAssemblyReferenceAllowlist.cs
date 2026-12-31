namespace Sandspire.Editor.Generators
{
    public static class TestAssemblyReferenceAllowlist
    {
        public static readonly (string SourceAssembly, string TargetAssembly, string ConsumingRow, int Quota,
            string BaselineRow)[] Entries =
        {
            ("Sandspire.Tests.Core", "Sandspire.Foundation", "PR-006EAAA", 35, "PR-006EAA"),
            ("Sandspire.Tests.Core", "Sandspire.Contracts", "PR-013B", 35, "PR-013B"),
            ("Sandspire.Tests.Core", "Sandspire.Gameplay.Unity", "PR-008B", 35, "PR-008B"),
            ("Sandspire.Tests.Core", "Sandspire.Runs", "PR-013AB", 35, "PR-013AB"),
            ("Sandspire.Tests.Core", "Sandspire.Infrastructure", "PR-013AD", 35, "PR-013AD"),
            ("Sandspire.Tests.Core", "Sandspire.Movement", "PR-019B", 35, "PR-019B"),
            ("Sandspire.Tests.Core", "Sandspire.Content", "PR-014D", 35, "PR-014D"),
            ("Sandspire.Tests.PlayMode", "Sandspire.Foundation", "PR-006EAAA", 35, "PR-006EAA"),
            ("Sandspire.Tests.PlayMode", "Sandspire.Gameplay.Unity", "PR-006EAAA", 35, "PR-006EAA"),
            ("Sandspire.Tests.Editor", "Sandspire.Foundation", "PR-006EAAA", 35, "PR-006EAA"),
            ("Sandspire.Tests.Editor", "Sandspire.Editor", "PR-006EAAA", 35, "PR-006EAA"),
            ("Sandspire.Tests.Editor", "Sandspire.Content", "PR-016AB", 35, "PR-016AB"),
            ("Sandspire.Tests.Editor", "Sandspire.Contracts", "PR-016AB", 35, "PR-016AB"),
        };
    }
}
