using System;

namespace Sandspire.Editor
{
    public sealed class CosmeticGemForecast
    {
        public int Purchases { get; }
        public int RemainingGems { get; }
        public int? MissionOnlyWeeks { get; }
        public int? WeeksWithFixedGems { get; }

        public CosmeticGemForecast(int fixedGems, int weeklyIncome, int price)
        {
            if (fixedGems < 0)
                throw new ArgumentOutOfRangeException(nameof(fixedGems));
            if (weeklyIncome < 0)
                throw new ArgumentOutOfRangeException(nameof(weeklyIncome));
            if (price <= 0)
                throw new ArgumentOutOfRangeException(nameof(price));

            Purchases = Math.DivRem(fixedGems, price, out int remainder);
            RemainingGems = remainder;
            MissionOnlyWeeks = WeeksToAfford(price, weeklyIncome);
            int shortfall = fixedGems >= price ? 0 : price - fixedGems;
            WeeksWithFixedGems = WeeksToAfford(shortfall, weeklyIncome);
        }

        private static int? WeeksToAfford(int shortfall, int weeklyIncome)
        {
            if (shortfall == 0)
                return 0;
            if (weeklyIncome == 0)
                return null;

            int weeks = Math.DivRem(shortfall, weeklyIncome, out int remainder);
            return remainder == 0 ? weeks : weeks + 1;
        }
    }
}
