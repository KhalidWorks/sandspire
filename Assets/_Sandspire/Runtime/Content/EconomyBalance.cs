using System.Collections.Generic;
using System.Numerics;
using Sandspire.Foundation;

namespace Sandspire.Content
{
    public sealed class EconomyBalance
    {
        public ContentId TowerId { get; }
        public IReadOnlyList<Reward> OrdinaryRooms { get; }
        public BossRewards Bosses { get; }
        public BranchMultipliers Branches { get; }

        public EconomyBalance(ContentId towerId, Reward[] ordinaryRooms, BossRewards bosses, BranchMultipliers branches)
        {
            TowerId = towerId;
            OrdinaryRooms = ContentSnapshot.Copy(ordinaryRooms);
            Bosses = bosses;
            Branches = branches;
        }

        public readonly struct Reward
        {
            public BigInteger Gold { get; }
            public BigInteger Xp { get; }

            public Reward(BigInteger gold, BigInteger xp) =>
                (Gold, Xp) = (gold, xp);
        }

        public readonly struct FirstClearReward
        {
            public BigInteger Gold { get; }
            public BigInteger Gems { get; }

            public FirstClearReward(BigInteger gold, BigInteger gems) =>
                (Gold, Gems) = (gold, gems);
        }

        public readonly struct BossRewards
        {
            public Reward MiniBoss { get; }
            public Reward FinalBoss { get; }
            public FirstClearReward FirstClear { get; }

            public BossRewards(Reward miniBoss, Reward finalBoss, FirstClearReward firstClear) =>
                (MiniBoss, FinalBoss, FirstClear) = (miniBoss, finalBoss, firstClear);
        }

        public readonly struct BranchMultipliers
        {
            public Multipliers Safe { get; }
            public Multipliers Risky { get; }

            public BranchMultipliers(Multipliers safe, Multipliers risky) =>
                (Safe, Risky) = (safe, risky);
        }

        public readonly struct Multipliers
        {
            public double Gold { get; }
            public double Xp { get; }

            public Multipliers(double gold, double xp) =>
                (Gold, Xp) = (gold, xp);
        }
    }
}
