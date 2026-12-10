using System;

namespace Sandspire.Foundation
{
    public readonly struct DashId : IEquatable<DashId>, IComparable<DashId>
    {
        public (RoomInstanceId Room, string Token) Attempt { get; }
        public int Sequence { get; }
        public bool IsValid => Attempt.Room.IsValid && !string.IsNullOrWhiteSpace(Attempt.Token);

        public DashId((RoomInstanceId Room, string Token) attempt, int sequence)
        {
            if (!attempt.Room.IsValid || string.IsNullOrWhiteSpace(attempt.Token))
                throw new ArgumentException("Invalid attempt.", nameof(attempt));
            if (sequence < 0) throw new ArgumentOutOfRangeException(nameof(sequence));
            Attempt = attempt;
            Sequence = sequence;
        }

        public bool Equals(DashId other) => Attempt.Room.Equals(other.Attempt.Room)
            && StringComparer.Ordinal.Equals(Attempt.Token, other.Attempt.Token) && Sequence == other.Sequence;
        public override bool Equals(object obj) => obj is DashId other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Attempt.Room, Attempt.Token, Sequence);
        public int CompareTo(DashId other)
        {
            int result = Attempt.Room.CompareTo(other.Attempt.Room);
            if (result != 0) return result;
            result = StringComparer.Ordinal.Compare(Attempt.Token, other.Attempt.Token);
            if (result != 0) return result;
            return Sequence.CompareTo(other.Sequence);
        }
    }
}
