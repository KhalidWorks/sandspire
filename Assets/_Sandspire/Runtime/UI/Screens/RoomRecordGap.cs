using System;

namespace Sandspire.UI.Screens
{
    public static class RoomRecordGap
    {
        public enum DisplayCase
        {
            NoPriorRecord,
            OneRoomShort,
            BelowRecord,
            Tie,
            Surpassed
        }

        public readonly struct Result
        {
            public Result(DisplayCase displayCase, int roomsToTie)
            {
                Case = displayCase;
                RoomsToTie = roomsToTie;
            }

            public DisplayCase Case { get; }
            public int RoomsToTie { get; }
        }

        public static Result Evaluate(int currentRoom, int? priorBestRoom)
        {
            if (currentRoom < 0)
                throw new ArgumentOutOfRangeException(nameof(currentRoom));
            if (priorBestRoom.HasValue && priorBestRoom.Value < 1)
                throw new ArgumentOutOfRangeException(nameof(priorBestRoom));
            if (!priorBestRoom.HasValue)
                return new Result(DisplayCase.NoPriorRecord, 0);
            if (currentRoom > priorBestRoom.Value)
                return new Result(DisplayCase.Surpassed, 0);
            int gap = priorBestRoom.Value - currentRoom;
            if (gap == 0)
                return new Result(DisplayCase.Tie, 0);
            return new Result(gap == 1 ? DisplayCase.OneRoomShort : DisplayCase.BelowRecord, gap);
        }
    }
}
