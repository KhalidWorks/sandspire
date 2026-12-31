using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using Sandspire.Foundation;
using static Sandspire.Content.ContentMappingInput;
using static Sandspire.Content.RoomTemplateDefinition;
namespace Sandspire.Content
{
    internal static class RoomDto
    {
        internal static RoomTemplateDefinition Map(ContentMappingInput data) =>
            data.Complete(new RoomTemplateDefinition(
                Id(data.Field("id"), RoomId),
                new RoomContext(Id(data.Field("tower_id"), TowerId),
                    Choice(data.Field("room_role"), "tutorial", "combat", "risk", "boss", "healing"),
                    Choice(data.Field("branch_type"), "normal", "safe", "risky"),
                    Nonempty(data.Field("reward_profile"))),
                new EncounterDefinition(data.Number("difficulty_budget", 0, double.MaxValue),
                    Nonempty(data.Field("mechanical_challenge")),
                    Unique(data.Array("enemy_pool"), PoolEnemy), Formations(data.Array("enemy_layouts", 0, 4))),
                new LayoutDefinition(Nonempty(data.Field("platform_layout")),
                    data.Array("hazard_set").Select(Nonempty).ToArray(),
                    data.Array("required_capabilities").Select(Nonempty).ToArray(),
                    EconomyDto.Whole(data.Field("validation_version"), 1))));
        private static ContentId[][] Formations(JArray items)
        {
            if (items.Count == 1) throw Error(items, "Use zero or two to four enemy layouts.");
            return items.Select(token => Array(token, 1).Select(PoolEnemy).ToArray()).ToArray();
        }
        private static ContentId PoolEnemy(JToken token) => Id(token, EnemyId);
        private static string Nonempty(JToken token) => Text(token).Length > 0
            ? Text(token) : throw Error(token, "Use a nonempty string.");
        internal static T[] Unique<T>(JArray items, Func<JToken, T> convert)
        {
            var seen = new HashSet<T>();
            return items.Select(token =>
            {
                var value = convert(token);
                if (!seen.Add(value)) throw Error(token, "Remove the duplicate array entry.");
                return value;
            }).ToArray();
        }
    }
}
