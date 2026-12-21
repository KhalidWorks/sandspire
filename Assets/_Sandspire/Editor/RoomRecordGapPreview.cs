using Sandspire.UI.Screens;

namespace Sandspire.Editor
{
    public static class RoomRecordGapPreview
    {
        public static (string Case, int RoomsToTie) Evaluate(int currentRoom, int? priorBestRoom)
        {
            var result = RoomRecordGap.Evaluate(currentRoom, priorBestRoom);
            return (result.Case.ToString(), result.RoomsToTie);
        }
    }
}
