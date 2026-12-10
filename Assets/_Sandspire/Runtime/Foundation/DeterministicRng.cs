using System;

namespace Sandspire.Foundation
{
    public sealed class DeterministicRng
    {
        public const int AlgorithmVersion = 1;

        private const ulong Increment = 0x9E3779B97F4A7C15UL;
        private ulong _state;

        public DeterministicRng(ulong seed)
        {
            _state = seed;
        }

        public ulong NextUInt64()
        {
            _state = unchecked(_state + Increment);
            return Mix(_state);
        }

        public static ulong DeriveRoomSeed(ulong runSeed, int roomIndex)
        {
            if (roomIndex < 0)
                throw new ArgumentOutOfRangeException(nameof(roomIndex));

            return Mix(runSeed ^ Mix(unchecked((ulong)roomIndex + Increment)));
        }

        public static ulong DeriveStreamSeed(ulong roomSeed, RoomRngStream stream)
        {
            if (stream < RoomRngStream.Templates || stream > RoomRngStream.Rewards)
                throw new ArgumentOutOfRangeException(nameof(stream));

            return Mix(roomSeed ^ (ulong)stream);
        }

        private static ulong Mix(ulong value)
        {
            unchecked
            {
                value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
                value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
                return value ^ (value >> 31);
            }
        }
    }
}
