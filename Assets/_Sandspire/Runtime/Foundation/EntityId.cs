using System;

namespace Sandspire.Foundation
{
    public readonly struct EntityId : IEquatable<EntityId>, IComparable<EntityId>
    {
        public RoomAttemptId Attempt { get; }
        public int Sequence { get; }
        public bool IsValid => Attempt.IsValid;

        public EntityId(RoomAttemptId attempt, int sequence)
        {
            if (!attempt.IsValid)
                throw new ArgumentException("Invalid attempt.", nameof(attempt));
            if (sequence < 0) throw new ArgumentOutOfRangeException(nameof(sequence));
            Attempt = attempt;
            Sequence = sequence;
        }

        public bool Equals(EntityId other) => Attempt.Equals(other.Attempt) && Sequence == other.Sequence;
        public override bool Equals(object obj) => obj is EntityId other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Attempt, Sequence);
        public int CompareTo(EntityId other)
        {
            int result = Attempt.CompareTo(other.Attempt);
            if (result != 0) return result;
            return Sequence.CompareTo(other.Sequence);
        }
    }
}
