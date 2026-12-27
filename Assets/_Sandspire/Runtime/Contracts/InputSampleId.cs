using System;

namespace Sandspire.Contracts
{
    /// <summary>Diagnostic identity shared by commands from the same input sample. Zero means absent.</summary>
    public readonly struct InputSampleId : IEquatable<InputSampleId>
    {
        public ulong Value { get; }
        public bool IsValid => Value != 0;

        public InputSampleId(ulong value) => Value = value;

        public bool Equals(InputSampleId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is InputSampleId other && Equals(other);
        public override int GetHashCode() => Value.GetHashCode();
    }
}
