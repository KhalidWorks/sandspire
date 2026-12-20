using NUnit.Framework;
using Audit = Sandspire.Editor.DeviceScenarioCoverageAudit;

namespace Sandspire.Tests.Editor
{
    public sealed class DeviceScenarioCoverageAuditTests
    {
        private static Audit.Session Session(string id, bool physical, int[] counts) => new Audit.Session
        {
            DeviceId = id, IsPhysical = physical, TowerTransitions = counts[0], MenuCycles = counts[1],
            LanguageSwitches = counts[2], Resumes = counts[3]
        };

        private static void Finding(Audit.Finding finding, string id, Audit.Scenario scenario, long[] values)
        {
            Assert.That(finding.DeviceId, Is.EqualTo(id));
            Assert.That(finding.Scenario, Is.EqualTo(scenario));
            Assert.That(finding.Observed, Is.EqualTo(values[0]));
            Assert.That(finding.Required, Is.EqualTo(values[1]));
            Assert.That(finding.Missing, Is.EqualTo(values[2]));
        }

        [Test]
        public void ExactCountsAcrossPhysicalSessions_ReturnNoShortfalls()
        {
            var findings = Audit.Audit(new[] { Session("a", true, new[] { 4, 10, 2, 6 }),
                Session("a", true, new[] { 6, 20, 3, 4 }) });
            Assert.That(findings, Is.Empty);
            Assert.That(Audit.Audit(new Audit.Session[0]), Is.Empty);
        }

        [Test]
        public void BelowMinimumCounts_ReportExactShortfalls()
        {
            var findings = Audit.Audit(new[] { Session("z", true, new[] { 11, 29, 4, 9 }),
                Session("A", true, new[] { 0, 31, 5, 10 }) });
            Assert.That(findings.Count, Is.EqualTo(4));
            Finding(findings[0], "A", Audit.Scenario.TowerTransitions, new long[] { 0, 10, 10 });
            Finding(findings[1], "z", Audit.Scenario.MenuCycles, new long[] { 29, 30, 1 });
            Finding(findings[2], "z", Audit.Scenario.LanguageSwitches, new long[] { 4, 5, 1 });
            Finding(findings[3], "z", Audit.Scenario.Resumes, new long[] { 9, 10, 1 });
        }

        [Test]
        public void EmulatorCounts_CannotFillPhysicalDeviceShortfall()
        {
            var emulator = Session("a", false, new[] { 100, 100, 100, 100 });
            var findings = Audit.Audit(new[] { emulator, Session("a", true, new[] { 9, 30, 5, 10 }) });
            Assert.That(findings.Count, Is.EqualTo(1));
            Finding(findings[0], "a", Audit.Scenario.TowerTransitions, new long[] { 9, 10, 1 });
            Assert.That(Audit.Audit(new[] { emulator }), Is.Empty);
        }

        [Test]
        public void OtherDeviceCounts_CannotFillPhysicalDeviceShortfall()
        {
            var findings = Audit.Audit(new[] { Session("a", true, new[] { 9, 30, 5, 10 }),
                Session("A", true, new[] { 100, 100, 100, 100 }),
                Session("b", true, new[] { 100, 100, 100, 100 }) });
            Assert.That(findings.Count, Is.EqualTo(1));
            Finding(findings[0], "a", Audit.Scenario.TowerTransitions, new long[] { 9, 10, 1 });
        }
    }
}
