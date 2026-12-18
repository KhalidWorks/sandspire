using System;
using System.Collections.Generic;
using System.Numerics;

namespace Sandspire.Editor
{
    public static class UpgradePriceAudit
    {
        public readonly struct Gold
        {
            public BigInteger Numerator { get; }
            public BigInteger Denominator { get; }

            public Gold(BigInteger numerator, BigInteger denominator)
            {
                if (denominator.IsZero) throw new ArgumentOutOfRangeException(nameof(denominator));
                if (denominator.Sign < 0) { numerator = -numerator; denominator = -denominator; }
                BigInteger divisor = BigInteger.GreatestCommonDivisor(BigInteger.Abs(numerator), denominator);
                Numerator = numerator / divisor;
                Denominator = denominator / divisor;
            }

            public static Gold operator +(Gold a, Gold b) =>
                new Gold(a.Numerator * b.Denominator + b.Numerator * a.Denominator, a.Denominator * b.Denominator);
            public static Gold operator -(Gold a, Gold b) =>
                new Gold(a.Numerator * b.Denominator - b.Numerator * a.Denominator, a.Denominator * b.Denominator);
        }

        public sealed class Targets
        {
            public Gold? Total { get; }
            public IReadOnlyList<Gold> Levels { get; }

            public Targets(Gold? total = null, IReadOnlyList<Gold> levels = null)
            {
                if (total.HasValue) ValidateGold(total.Value, nameof(total));
                Total = total;
                if (levels == null) return;
                var copy = new Gold[levels.Count];
                for (int i = 0; i < copy.Length; i++)
                {
                    ValidateGold(levels[i], nameof(levels));
                    copy[i] = levels[i];
                }
                Levels = Array.AsReadOnly(copy);
            }
        }

        public sealed class Report
        {
            public IReadOnlyList<Gold> Prices { get; internal set; }
            public Gold Total { get; internal set; }
            public IReadOnlyList<int> FractionalLevels { get; internal set; }
            public Targets Targets { get; internal set; }
            public Gold? TotalDifference { get; internal set; }
            public IReadOnlyList<Gold> LevelDifferences { get; internal set; }
        }

        public static Report FixedSchedule(IReadOnlyList<Gold> prices, Targets targets = null)
        {
            if (prices == null) throw new ArgumentNullException(nameof(prices));
            if (prices.Count == 0) throw new ArgumentException("Schedule must not be empty.", nameof(prices));
            var copy = new Gold[prices.Count];
            for (int i = 0; i < copy.Length; i++)
            {
                ValidateGold(prices[i], nameof(prices));
                copy[i] = prices[i];
            }
            return CreateReport(copy, targets);
        }

        public static Report RationalCurve(BigInteger basePrice, Gold slope, int levels, Targets targets = null)
        {
            if (basePrice.Sign < 0) throw new ArgumentOutOfRangeException(nameof(basePrice));
            if (slope.Denominator.IsZero) throw new ArgumentException("Invalid slope.", nameof(slope));
            if (levels <= 0) throw new ArgumentOutOfRangeException(nameof(levels));
            var prices = new Gold[levels];
            for (int i = 0; i < levels; i++)
            {
                prices[i] = new Gold(basePrice * (slope.Denominator + slope.Numerator * i), slope.Denominator);
                ValidateGold(prices[i], nameof(slope));
            }
            return CreateReport(prices, targets);
        }

        private static void ValidateGold(Gold value, string name)
        {
            if (value.Denominator.IsZero || value.Numerator.Sign < 0)
                throw new ArgumentException("Gold must be valid and nonnegative.", name);
        }

        private static Report CreateReport(Gold[] prices, Targets targets)
        {
            if (targets?.Levels != null && targets.Levels.Count != prices.Length)
                throw new ArgumentException("Target count must match prices.", nameof(targets));
            var total = new Gold(0, 1);
            var fractional = new List<int>();
            Gold[] differences = targets?.Levels == null ? null : new Gold[prices.Length];
            for (int i = 0; i < prices.Length; i++)
            {
                total += prices[i];
                if (prices[i].Numerator % prices[i].Denominator != 0) fractional.Add(i + 1);
                if (differences != null) differences[i] = prices[i] - targets.Levels[i];
            }
            return new Report
            {
                Prices = Array.AsReadOnly(prices), Total = total, FractionalLevels = fractional.AsReadOnly(),
                Targets = targets, TotalDifference = targets?.Total is Gold target ? total - target : (Gold?)null,
                LevelDifferences = differences == null ? null : Array.AsReadOnly(differences)
            };
        }
    }
}
