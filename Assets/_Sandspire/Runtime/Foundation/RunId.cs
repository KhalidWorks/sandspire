using System;

namespace Sandspire.Foundation
{
    public readonly struct RunId : IEquatable<RunId>, IComparable<RunId>
    {
        public string Value { get; }
        public bool IsValid => Value != null;

        public RunId(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Value must not be blank.", nameof(value));
            Value = value;
        }

        public bool Equals(RunId other) => StringComparer.Ordinal.Equals(Value, other.Value);
        public override bool Equals(object obj) => obj is RunId other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Value);
        public int CompareTo(RunId other) => StringComparer.Ordinal.Compare(Value, other.Value);
    }
}
