using System.Linq;
using System.Numerics;
using Newtonsoft.Json.Linq;
using static Sandspire.Content.ContentMappingInput;
using static Sandspire.Content.EconomyBalance;

namespace Sandspire.Content
{
    internal static class EconomyDto
    {
        internal static EconomyBalance Map(ContentMappingInput data) => data.Complete(new EconomyBalance(
            Id(data.Field("tower_id"), TowerId),
            data.Array("ordinary_rooms", 10, 10).Select(token => ReadReward(new ContentMappingInput(token))).ToArray(),
            new BossRewards(ReadReward(data.Object("mini_boss")), ReadReward(data.Object("final_boss")),
                FirstClear(data.Object("first_clear"))),
            new BranchMultipliers(Branch(data.Object("safe")), Branch(data.Object("risky")))));

        private static Reward ReadReward(ContentMappingInput data) =>
            data.Complete(new Reward(Whole(data.Field("gold"), 0), Whole(data.Field("xp"), 0)));

        private static FirstClearReward FirstClear(ContentMappingInput data) =>
            data.Complete(new FirstClearReward(Whole(data.Field("gold"), 0), Whole(data.Field("gems"), 0)));

        private static Multipliers Branch(ContentMappingInput data) =>
            data.Complete(new Multipliers(data.Number("gold", 1, 1.5), data.Number("xp", 1, 1.25)));

        internal static BigInteger Whole(JToken token, int min)
        {
            if (token.Type != JTokenType.Integer)
                throw Error(token, "Use a JSON integer.");
            var value = ((JValue)token).Value is BigInteger exact ? exact : new BigInteger(token.Value<long>());
            if (value < min) throw Error(token, $"Use an integer of at least {min}.");
            return value;
        }
    }
}
