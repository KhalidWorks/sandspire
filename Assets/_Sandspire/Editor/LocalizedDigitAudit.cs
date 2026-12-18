using System.Collections.Generic;

namespace Sandspire.Editor
{
    public static class LocalizedDigitAudit
    {
        public static List<KeyValuePair<string, string>> Audit(IEnumerable<KeyValuePair<string, string>> entries)
        {
            var findings = new List<KeyValuePair<string, string>>();
            foreach (var entry in entries)
            {
                var text = entry.Value;
                for (var index = 0; index < text.Length;)
                {
                    var width = char.IsSurrogatePair(text, index) ? 2 : 1;
                    if (char.IsDigit(text, index) && (text[index] < '0' || text[index] > '9'))
                    {
                        findings.Add(new KeyValuePair<string, string>(entry.Key, text.Substring(index, width)));
                    }
                    index += width;
                }
            }
            return findings;
        }
    }
}
