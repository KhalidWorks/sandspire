using System;
using System.Globalization;

namespace Sandspire.Foundation
{
    public readonly struct RewardKey : IEquatable<RewardKey>, IComparable<RewardKey>
    {
        public string Value { get; }
        public bool IsValid => Value != null;

        public RewardKey(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Value must not be blank.", nameof(value));
            Value = value;
        }

        public static RewardKey FromComponents(string discriminator, string first, string second)
        {
            if (string.IsNullOrWhiteSpace(discriminator))
                throw new ArgumentException("Blank field.", nameof(discriminator));
            if (string.IsNullOrWhiteSpace(first)) throw new ArgumentException("Blank field.", nameof(first));
            if (string.IsNullOrWhiteSpace(second)) throw new ArgumentException("Blank field.", nameof(second));
            return new RewardKey(string.Concat(Frame(discriminator), Frame(first), Frame(second)));
        }

        private static string Frame(string value) => string.Concat(value.Length.ToString(CultureInfo.InvariantCulture),
            ":", value);

        public bool Equals(RewardKey other) => StringComparer.Ordinal.Equals(Value, other.Value);
        public override bool Equals(object obj) => obj is RewardKey other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Value);
        public int CompareTo(RewardKey other) => StringComparer.Ordinal.Compare(Value, other.Value);
    }
}
