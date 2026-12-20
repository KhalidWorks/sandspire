using System.Collections.Generic;

namespace Sandspire.Editor
{
    public static class DeviceSettingAvailabilityAudit
    {
        public enum OptionKind { Other, Vibration, SixtyFps }
        public enum FindingReason { EnabledUnsupportedOption, MissingUnavailableIndicator }

        public struct Option
        {
            public string Identity { get; set; }
            public OptionKind Kind { get; set; }
            public bool Supported { get; set; }
            public bool Visible { get; set; }
            public bool Enabled { get; set; }
            public bool HasUnavailableIndicator { get; set; }
        }

        public readonly struct Finding
        {
            public Finding(string identity, FindingReason reason)
            {
                Identity = identity;
                Reason = reason;
            }

            public string Identity { get; }
            public FindingReason Reason { get; }
        }

        public static IReadOnlyList<Finding> Audit(IReadOnlyList<Option> options)
        {
            var findings = new List<Finding>();
            foreach (var option in options)
            {
                if (!option.Visible || option.Supported || option.Kind == OptionKind.Other)
                    continue;
                if (option.Kind != OptionKind.Vibration && option.Kind != OptionKind.SixtyFps)
                    continue;
                if (option.Enabled)
                    findings.Add(new Finding(option.Identity, FindingReason.EnabledUnsupportedOption));
                if (!option.HasUnavailableIndicator)
                    findings.Add(new Finding(option.Identity, FindingReason.MissingUnavailableIndicator));
            }
            return findings;
        }
    }
}
