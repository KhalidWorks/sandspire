using Sandspire.Economy;

namespace Sandspire.Editor
{
    public static class SummonedDefeatGoldAdmissionPreview
    {
        public static bool AllowsGold(bool isSummoned, bool isRoomBudgeted)
        {
            return SummonedDefeatGoldAdmission.AllowsGold(isSummoned, isRoomBudgeted);
        }
    }
}
