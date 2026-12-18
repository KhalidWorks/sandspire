using System.Collections.Generic;
using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public sealed class LocalizedDigitAuditTests
    {
        [Test]
        public void MixedScriptWithAsciiDigits_ReturnsNoFindings()
        {
            var entries = new[] { Pair("ar", "عربي English 0123456789 !"), Pair("en", "English عربي 9876543210 %") };
            Assert.That(LocalizedDigitAudit.Audit(entries), Is.Empty);
        }

        [TestCase("ar")]
        [TestCase("en")]
        public void ArabicIndicDigits_ReportOriginalKeyAndCharacter(string key)
        {
            const string digits = "٠١٢٣٤٥٦٧٨٩۰۱۲۳۴۵۶۷۸۹";
            var findings = LocalizedDigitAudit.Audit(new[] { Pair(key, digits) });
            Assert.That(findings.Count, Is.EqualTo(20));
            for (var i = 0; i < digits.Length; i++)
            {
                Assert.That(findings[i], Is.EqualTo(Pair(key, digits.Substring(i, 1))));
            }
        }

        [Test]
        public void OtherUnicodeDigits_ReportWholeDecimalCharacters()
        {
            var findings = LocalizedDigitAudit.Audit(new[] { Pair("mixed", "१²𝟙") });
            Assert.That(findings, Is.EqualTo(new[] { Pair("mixed", "१"), Pair("mixed", "𝟙") }));
        }

        [Test]
        public void Audit_PreservesInputsAndReportsEachOccurrence()
        {
            var entries = new[] { Pair("key١", "a١1١"), Pair("second", "٢ and ١"), Pair("only٣", "ok 3") };
            var before = (KeyValuePair<string, string>[])entries.Clone();
            var findings = LocalizedDigitAudit.Audit(entries);
            Assert.That(findings, Is.EqualTo(new[]
            {
                Pair("key١", "١"), Pair("key١", "١"), Pair("second", "٢"), Pair("second", "١")
            }));
            Assert.That(entries, Is.EqualTo(before));
        }

        [Test]
        public void EmptyInput_ReturnsNoFindings()
        {
            Assert.That(LocalizedDigitAudit.Audit(new KeyValuePair<string, string>[0]), Is.Empty);
            Assert.That(LocalizedDigitAudit.Audit(new[] { Pair("empty", "") }), Is.Empty);
        }

        private static KeyValuePair<string, string> Pair(string key, string value)
        {
            return new KeyValuePair<string, string>(key, value);
        }
    }
}
