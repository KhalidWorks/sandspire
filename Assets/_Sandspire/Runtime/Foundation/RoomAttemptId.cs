using System;

namespace Sandspire.Foundation
{
    public readonly struct RoomAttemptId : IEquatable<RoomAttemptId>, IComparable<RoomAttemptId>
    {
        public RoomInstanceId Room { get; }
        public string Token { get; }
        public bool IsValid => Room.IsValid && Token != null;

        public RoomAttemptId(RoomInstanceId room, string token)
        {
            if (!room.IsValid) throw new ArgumentException("Invalid room.", nameof(room));
            if (string.IsNullOrWhiteSpace(token)) throw new ArgumentException("Blank token.", nameof(token));
            Room = room;
            Token = token;
        }

        public bool Equals(RoomAttemptId other) => Room.Equals(other.Room)
            && StringComparer.Ordinal.Equals(Token, other.Token);
        public override bool Equals(object obj) => obj is RoomAttemptId other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Room, Token);
        public int CompareTo(RoomAttemptId other)
        {
            int result = Room.CompareTo(other.Room);
            return result != 0 ? result : StringComparer.Ordinal.Compare(Token, other.Token);
        }
    }
}
