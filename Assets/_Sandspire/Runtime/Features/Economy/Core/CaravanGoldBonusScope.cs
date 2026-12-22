using Sandspire.Contracts;

namespace Sandspire.Economy
{
    public static class CaravanGoldBonusScope
    {
        public enum Category { Unknown, Room, FirstClear, Mission }

        public static bool IsEligible(Category category, RewardKind currency)
        {
            return category == Category.Room && currency == RewardKind.Gold;
        }
    }
}
