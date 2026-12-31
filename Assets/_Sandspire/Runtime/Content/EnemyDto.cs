using System.Linq;
using Newtonsoft.Json.Linq;
using static Sandspire.Content.ContentMappingInput;
using static Sandspire.Content.EnemyDefinition;

namespace Sandspire.Content
{
    internal static class EnemyDto
    {
        internal static EnemyDefinition Map(ContentMappingInput data)
        {
            var durability = data.Object("durability");
            return data.Complete(new EnemyDefinition(Id(data.Field("id"), EnemyId),
                (Match(data.Field("localization_key"), LocalizationKey),
                    Choice(data.Field("faction"), "qarin", "mirage_beasts", "machines_constructs", "spirits_smoke"),
                    Id(data.Field("first_tower_id"), TowerId)),
                durability.Complete(durability.Integer("base_sword_hits", 1, 3)),
                data.Array("behavior_modules", 1, 16).Select(Module).ToArray()));
        }

        private static BehaviorModule Module(JToken token)
        {
            var data = new ContentMappingInput(token);
            var type = data.Field("type");
            var parameters = data.Object("parameters");
            BehaviorModule module = Text(type) switch
            {
                "approach" => new BehaviorModule.Approach(parameters.Number("trigger_distance", 0, 100),
                    parameters.Number("speed", 0, 100)),
                "melee_attack" => new BehaviorModule.MeleeAttack(parameters.Number("telegraph_duration", 0.001, 60),
                    parameters.Number("range", 0, 100), parameters.Integer("damage", 0, 6)),
                "ranged_attack" => new BehaviorModule.RangedAttack(parameters.Number("telegraph_duration", 0.001, 60),
                    parameters.Number("range", 0, 100), parameters.Number("projectile_speed", 0.001, 500),
                    parameters.Integer("damage", 0, 6)),
                "directional_shield" => Shield(parameters),
                "weak_point" => new BehaviorModule.WeakPoint(parameters.Number("exposure_duration", 0, 60),
                    parameters.Integer("sword_hits", 1, 3)),
                "summon" => new BehaviorModule.Summon(Id(parameters.Field("enemy_id"), EnemyId),
                    parameters.Number("interval", 0.001, 60), parameters.Integer("active_limit", 0, 6)),
                "revival" => new BehaviorModule.Revival(parameters.Number("duration", 0.001, 60),
                    parameters.Integer("active_limit", 0, 6), parameters.Integer("revivals_per_target", 0, 6)),
                _ => throw Error(type, "Use a supported enemy behavior type: approach, melee_attack, ranged_attack, " +
                    "directional_shield, weak_point, summon, or revival.")
            };
            return data.Complete(parameters.Complete(module));
        }

        private static BehaviorModule.DirectionalShield Shield(ContentMappingInput data) =>
            new BehaviorModule.DirectionalShield(Choice(data.Field("protected_side"), "front", "back"),
                RoomDto.Unique(data.Array("exposed_sides", 1, 3), token => Choice(token, "front", "back", "above")),
                RoomDto.Unique(data.Array("exposure_triggers", 1, 2),
                    token => Choice(token, "turning", "after_attack")),
                data.Number("exposure_duration", 0, 60));
    }
}
