using System;

namespace Sandspire.Foundation
{
    public readonly struct ContentId : IEquatable<ContentId>, IComparable<ContentId>
    {
        public string Value { get; }
        public bool IsValid => Value != null;

        public ContentId(string value)
        {
            if (!ValidToken(value)) throw new ArgumentException("Invalid content token.", nameof(value));
            Value = value;
        }

        private static bool ValidToken(string value)
        {
            if (string.IsNullOrEmpty(value) || value[0] < 'A' || value[0] > 'Z') return false;
            bool suffix = false;
            for (int i = 1; i < value.Length; i++)
            {
                char c = value[i];
                if (c == '-' && !suffix && i < value.Length - 1) { suffix = true; continue; }
                if (!AllowedCharacter(c, suffix)) return false;
            }
            return true;
        }

        private static bool AllowedCharacter(char c, bool suffix)
        {
            return (c >= '0' && c <= '9') || (!suffix && c >= 'A' && c <= 'Z');
        }

        public bool Equals(ContentId other) => StringComparer.Ordinal.Equals(Value, other.Value);
        public override bool Equals(object obj) => obj is ContentId other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Value);
        public int CompareTo(ContentId other) => StringComparer.Ordinal.Compare(Value, other.Value);
    }
}
