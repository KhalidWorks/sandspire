using Sandspire.Contracts;
using Sandspire.Economy;

namespace Sandspire.Editor
{
    public static class CaravanGoldBonusScopePreview
    {
        public enum Category { Unknown, Room, FirstClear, Mission }
        public enum Currency { Unknown, Gold, Gems }

        public static bool IsEligible(Category category, Currency currency)
        {
            return CaravanGoldBonusScope.IsEligible(ToCategory(category), ToCurrency(currency));
        }

        private static CaravanGoldBonusScope.Category ToCategory(Category category)
        {
            return category switch
            {
                Category.Room => CaravanGoldBonusScope.Category.Room,
                Category.FirstClear => CaravanGoldBonusScope.Category.FirstClear,
                Category.Mission => CaravanGoldBonusScope.Category.Mission,
                _ => CaravanGoldBonusScope.Category.Unknown
            };
        }

        private static RewardKind ToCurrency(Currency currency)
        {
            return currency switch
            {
                Currency.Gold => RewardKind.Gold,
                Currency.Gems => RewardKind.Gems,
                _ => (RewardKind)(-1)
            };
        }
    }
}
