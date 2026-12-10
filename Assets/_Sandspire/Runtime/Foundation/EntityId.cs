using System;

namespace Sandspire.Foundation
{
    public readonly struct EntityId : IEquatable<EntityId>, IComparable<EntityId>
    {
        public (RoomInstanceId Room, string Token) Attempt { get; }
        public int Sequence { get; }
        public bool IsValid => Attempt.Room.IsValid && !string.IsNullOrWhiteSpace(Attempt.Token);

        public EntityId((RoomInstanceId Room, string Token) attempt, int sequence)
        {
            if (!attempt.Room.IsValid || string.IsNullOrWhiteSpace(attempt.Token))
                throw new ArgumentException("Invalid attempt.", nameof(attempt));
            if (sequence < 0) throw new ArgumentOutOfRangeException(nameof(sequence));
            Attempt = attempt;
            Sequence = sequence;
        }

        public bool Equals(EntityId other) => Attempt.Room.Equals(other.Attempt.Room)
            && StringComparer.Ordinal.Equals(Attempt.Token, other.Attempt.Token) && Sequence == other.Sequence;
        public override bool Equals(object obj) => obj is EntityId other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Attempt.Room, Attempt.Token, Sequence);
        public int CompareTo(EntityId other)
        {
            int result = Attempt.Room.CompareTo(other.Attempt.Room);
            if (result != 0) return result;
            result = StringComparer.Ordinal.Compare(Attempt.Token, other.Attempt.Token);
            if (result != 0) return result;
            return Sequence.CompareTo(other.Sequence);
        }
    }
}
