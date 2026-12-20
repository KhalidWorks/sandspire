using System;
using System.Collections.Generic;

namespace Sandspire.Editor
{
    public static class LocaleKeyParityAudit
    {
        public readonly struct Finding
        {
            public Finding(string locale, string kind, string key)
            {
                Locale = locale;
                Kind = kind;
                Key = key;
            }

            public string Locale { get; }
            public string Kind { get; }
            public string Key { get; }
        }

        public static List<Finding> Audit(
            IEnumerable<KeyValuePair<string, string>> arabic,
            IEnumerable<KeyValuePair<string, string>> english)
        {
            var findings = new List<Finding>();
            var ar = Collect(arabic, "ar", findings);
            var en = Collect(english, "en", findings);
            Missing(ar, en, "en", findings);
            Missing(en, ar, "ar", findings);
            findings.Sort(Compare);
            return findings;
        }

        private static HashSet<string> Collect(
            IEnumerable<KeyValuePair<string, string>> entries, string locale, List<Finding> findings)
        {
            var keys = new HashSet<string>(StringComparer.Ordinal);
            var duplicates = new HashSet<string>(StringComparer.Ordinal);
            var blanks = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in entries)
            {
                if (!keys.Add(entry.Key) && duplicates.Add(entry.Key))
                    findings.Add(new Finding(locale, "duplicate", entry.Key));
                if (string.IsNullOrWhiteSpace(entry.Value) && blanks.Add(entry.Key))
                    findings.Add(new Finding(locale, "blank", entry.Key));
            }
            return keys;
        }

        private static void Missing(
            HashSet<string> source, HashSet<string> target, string locale, List<Finding> findings)
        {
            foreach (var key in source)
                if (!target.Contains(key))
                    findings.Add(new Finding(locale, "missing", key));
        }

        private static int Compare(Finding left, Finding right)
        {
            int result = StringComparer.Ordinal.Compare(left.Locale, right.Locale);
            if (result != 0) return result;
            result = StringComparer.Ordinal.Compare(left.Kind, right.Kind);
            return result != 0 ? result : StringComparer.Ordinal.Compare(left.Key, right.Key);
        }
    }
}
