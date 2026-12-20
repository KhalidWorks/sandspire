using System.Collections.Generic;
using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public sealed class LocaleKeyParityAuditTests
    {
        private static KeyValuePair<string, string> Pair(string key, string value)
            => new KeyValuePair<string, string>(key, value);

        private static string[] Describe(List<LocaleKeyParityAudit.Finding> findings)
        {
            var result = new string[findings.Count];
            for (int i = 0; i < findings.Count; i++)
                result[i] = findings[i].Locale + ":" + findings[i].Kind + ":" + findings[i].Key;
            return result;
        }

        [Test]
        public void IdenticalCoverage_ReturnsNoFindings()
        {
            var ar = new[] { Pair("a", "ع"), Pair("b", "ب") };
            var en = new[] { Pair("b", "B"), Pair("a", "A") };
            Assert.That(Describe(LocaleKeyParityAudit.Audit(ar, en)), Is.Empty);
            Assert.That(Describe(LocaleKeyParityAudit.Audit(new KeyValuePair<string, string>[0],
                new KeyValuePair<string, string>[0])), Is.Empty);
        }

        [Test]
        public void MissingKeys_ReportAbsentLocale()
        {
            var ar = new[] { Pair("key", "a"), Pair("only.ar", "a") };
            var en = new[] { Pair("Key", "e"), Pair("only.en", "e") };
            Assert.That(Describe(LocaleKeyParityAudit.Audit(ar, en)), Is.EqualTo(new[] {
                "ar:missing:Key", "ar:missing:only.en", "en:missing:key", "en:missing:only.ar" }));
            Assert.That(Describe(LocaleKeyParityAudit.Audit(ar, new KeyValuePair<string, string>[0])),
                Is.EqualTo(new[] { "en:missing:key", "en:missing:only.ar" }));
        }

        [Test]
        public void DuplicateKeys_ReportEachAffectedLocale()
        {
            var ar = new[] { Pair("shared", "a"), Pair("repeat", "a"), Pair("repeat", "b"),
                Pair("repeat", "c") };
            var en = new[] { Pair("shared", "e"), Pair("repeat", "e"), Pair("repeat", "f") };
            Assert.That(Describe(LocaleKeyParityAudit.Audit(ar, en)),
                Is.EqualTo(new[] { "ar:duplicate:repeat", "en:duplicate:repeat" }));
        }

        [Test]
        public void BlankTranslations_ReportPresentKeys()
        {
            var ar = new[] { Pair("null", null), Pair("empty", ""), Pair("space", " \t"),
                Pair("dup", "valid"), Pair("dup", ""), Pair("dup", null) };
            var en = new[] { Pair("null", "ok"), Pair("empty", "ok"), Pair("space", "ok"),
                Pair("dup", "ok"), Pair("english", "\n") };
            Assert.That(Describe(LocaleKeyParityAudit.Audit(ar, en)), Is.EqualTo(new[] {
                "ar:blank:dup", "ar:blank:empty", "ar:blank:null", "ar:blank:space",
                "ar:duplicate:dup", "ar:missing:english", "en:blank:english" }));
        }

        [Test]
        public void Audit_PreservesInputsAndFindingOrder()
        {
            var ar = new[] { Pair("z", ""), Pair("b", "a"), Pair("b", "a"), Pair("a", "a") };
            var en = new[] { Pair("x", ""), Pair("b", "e"), Pair("b", "e") };
            var arCopy = (KeyValuePair<string, string>[])ar.Clone();
            var enCopy = (KeyValuePair<string, string>[])en.Clone();
            var expected = new[] { "ar:blank:z", "ar:duplicate:b", "ar:missing:x", "en:blank:x",
                "en:duplicate:b", "en:missing:a", "en:missing:z" };
            Assert.That(Describe(LocaleKeyParityAudit.Audit(ar, en)), Is.EqualTo(expected));
            Assert.That(ar, Is.EqualTo(arCopy));
            Assert.That(en, Is.EqualTo(enCopy));
            System.Array.Reverse(arCopy);
            System.Array.Reverse(enCopy);
            Assert.That(Describe(LocaleKeyParityAudit.Audit(arCopy, enCopy)), Is.EqualTo(expected));
        }
    }
}
