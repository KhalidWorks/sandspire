using NUnit.Framework;
using Audit = Sandspire.Editor.DeviceSettingAvailabilityAudit;

namespace Sandspire.Tests.Editor
{
    public sealed class DeviceSettingAvailabilityAuditTests
    {
        [TestCase(Audit.OptionKind.Vibration)]
        [TestCase(Audit.OptionKind.SixtyFps)]
        public void HiddenUnsupportedOption_ReportsNoFindings(Audit.OptionKind kind)
        {
            var option = new Audit.Option { Kind = kind, Visible = false, Enabled = true };
            Assert.That(Audit.Audit(new[] { option }), Is.Empty);
        }

        [TestCase(Audit.OptionKind.Vibration)]
        [TestCase(Audit.OptionKind.SixtyFps)]
        public void VisibleDisabledLabeledUnsupportedOption_ReportsNoFindings(Audit.OptionKind kind)
        {
            var option = new Audit.Option { Kind = kind, Visible = true, HasUnavailableIndicator = true };
            Assert.That(Audit.Audit(new[] { option }), Is.Empty);
        }

        [TestCase(Audit.OptionKind.Vibration)]
        [TestCase(Audit.OptionKind.SixtyFps)]
        public void VisibleEnabledUnsupportedOption_ReportsEnabledFinding(Audit.OptionKind kind)
        {
            var option = new Audit.Option
            {
                Identity = "option", Kind = kind, Visible = true, Enabled = true, HasUnavailableIndicator = true
            };
            var findings = Audit.Audit(new[] { option });
            Assert.That(findings, Has.Count.EqualTo(1));
            Assert.That(findings[0].Identity, Is.EqualTo("option"));
            Assert.That(findings[0].Reason, Is.EqualTo(Audit.FindingReason.EnabledUnsupportedOption));
        }

        [TestCase(Audit.OptionKind.Vibration)]
        [TestCase(Audit.OptionKind.SixtyFps)]
        public void VisibleUnlabeledUnsupportedOption_ReportsMissingIndicator(Audit.OptionKind kind)
        {
            var option = new Audit.Option { Identity = "option", Kind = kind, Visible = true };
            var findings = Audit.Audit(new[] { option });
            Assert.That(findings, Has.Count.EqualTo(1));
            Assert.That(findings[0].Identity, Is.EqualTo("option"));
            Assert.That(findings[0].Reason, Is.EqualTo(Audit.FindingReason.MissingUnavailableIndicator));
        }

        [TestCase(Audit.OptionKind.Vibration)]
        [TestCase(Audit.OptionKind.SixtyFps)]
        public void VisibleEnabledUnlabeledUnsupportedOption_ReportsBothFindings(Audit.OptionKind kind)
        {
            var options = new[]
            {
                new Audit.Option { Identity = "first", Kind = kind, Visible = true, Enabled = true },
                new Audit.Option { Identity = "second", Kind = kind, Visible = true, Enabled = true }
            };
            var findings = Audit.Audit(options);
            Assert.That(findings, Has.Count.EqualTo(4));
            Assert.That(findings[0].Identity, Is.EqualTo("first"));
            Assert.That(findings[0].Reason, Is.EqualTo(Audit.FindingReason.EnabledUnsupportedOption));
            Assert.That(findings[1].Identity, Is.EqualTo("first"));
            Assert.That(findings[1].Reason, Is.EqualTo(Audit.FindingReason.MissingUnavailableIndicator));
            Assert.That(findings[2].Identity, Is.EqualTo("second"));
            Assert.That(findings[2].Reason, Is.EqualTo(Audit.FindingReason.EnabledUnsupportedOption));
            Assert.That(findings[3].Identity, Is.EqualTo("second"));
            Assert.That(findings[3].Reason, Is.EqualTo(Audit.FindingReason.MissingUnavailableIndicator));
        }

        [TestCase(Audit.OptionKind.Vibration, true)]
        [TestCase(Audit.OptionKind.SixtyFps, true)]
        [TestCase(Audit.OptionKind.Other, false)]
        public void SupportedOrUnrelatedOption_ReportsNoFindings(Audit.OptionKind kind, bool supported)
        {
            var option = new Audit.Option { Kind = kind, Supported = supported, Visible = true, Enabled = true };
            Assert.That(Audit.Audit(new[] { option }), Is.Empty);
        }
    }
}
