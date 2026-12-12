using Sandspire.Foundation;

namespace Sandspire.Contracts
{
    public readonly struct RoomCleared
    {
        public readonly RoomInstanceId RoomInstanceId;
        public RoomCleared(RoomInstanceId roomInstanceId)
            => RoomInstanceId = roomInstanceId;
    }
}
