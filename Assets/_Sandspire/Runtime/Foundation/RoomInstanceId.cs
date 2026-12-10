using System;

namespace Sandspire.Foundation
{
    public readonly struct RoomInstanceId : IEquatable<RoomInstanceId>, IComparable<RoomInstanceId>
    {
        public RunId RunId { get; }
        public int RoomIndex { get; }
        public bool IsValid => RunId.IsValid && RoomIndex > 0;

        public RoomInstanceId(RunId runId, int roomIndex)
        {
            if (!runId.IsValid) throw new ArgumentException("Invalid run.", nameof(runId));
            if (roomIndex < 1) throw new ArgumentOutOfRangeException(nameof(roomIndex));
            RunId = runId;
            RoomIndex = roomIndex;
        }

        public bool Equals(RoomInstanceId other) => RunId.Equals(other.RunId) && RoomIndex == other.RoomIndex;
        public override bool Equals(object obj) => obj is RoomInstanceId other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(RunId, RoomIndex);
        public int CompareTo(RoomInstanceId other)
        {
            int result = RunId.CompareTo(other.RunId);
            return result != 0 ? result : RoomIndex.CompareTo(other.RoomIndex);
        }
    }
}
