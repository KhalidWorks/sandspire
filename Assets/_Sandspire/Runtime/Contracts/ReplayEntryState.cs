using Sandspire.Foundation;
namespace Sandspire.Contracts
{
    public readonly struct ReplayEntryState
    {
        public readonly RoomAttemptId Attempt;
        // Validate via DeterministicRng.DeriveRoomSeed(runSeed, Attempt.Room.RoomIndex).
        public readonly ulong RoomSeed;
        public readonly (ContentId RoomDefinition, Vec2 Position) Spawn;
        public readonly ReplayFeelSettings Settings;
        public ReplayEntryState(RoomAttemptId attempt, ulong roomSeed,
            (ContentId RoomDefinition, Vec2 Position) spawn, ReplayFeelSettings settings)
            => (Attempt, RoomSeed, Spawn, Settings) = (attempt, roomSeed, spawn, settings);
    }
}
