namespace Sandspire.Economy
{
    public static class SummonedDefeatGoldAdmission
    {
        public static bool AllowsGold(bool isSummoned, bool isRoomBudgeted)
        {
            return !isSummoned || isRoomBudgeted;
        }
    }
}
