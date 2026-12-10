using System;

namespace Sandspire.Foundation
{
    public readonly struct TransactionId : IEquatable<TransactionId>, IComparable<TransactionId>
    {
        public string Value { get; }
        public bool IsValid => Value != null;

        public TransactionId(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Value must not be blank.", nameof(value));
            Value = value;
        }

        public bool Equals(TransactionId other) => StringComparer.Ordinal.Equals(Value, other.Value);
        public override bool Equals(object obj) => obj is TransactionId other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Value);
        public int CompareTo(TransactionId other) => StringComparer.Ordinal.Compare(Value, other.Value);
    }
}
