using System;

namespace Sandspire.Foundation
{
    public readonly struct SaveRequestId : IEquatable<SaveRequestId>, IComparable<SaveRequestId>
    {
        public string Value { get; }
        public bool IsValid => Value != null;

        public SaveRequestId(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Value must not be blank.", nameof(value));
            Value = value;
        }

        public bool Equals(SaveRequestId other) => StringComparer.Ordinal.Equals(Value, other.Value);
        public override bool Equals(object obj) => obj is SaveRequestId other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Value);
        public int CompareTo(SaveRequestId other) => StringComparer.Ordinal.Compare(Value, other.Value);
    }
}
