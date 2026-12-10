using System;

namespace Sandspire.Foundation
{
    public readonly struct OperationId : IEquatable<OperationId>, IComparable<OperationId>
    {
        public string Value { get; }
        public bool IsValid => Value != null;

        public OperationId(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Value must not be blank.", nameof(value));
            Value = value;
        }

        public bool Equals(OperationId other) => StringComparer.Ordinal.Equals(Value, other.Value);
        public override bool Equals(object obj) => obj is OperationId other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Value);
        public int CompareTo(OperationId other) => StringComparer.Ordinal.Compare(Value, other.Value);
    }
}
