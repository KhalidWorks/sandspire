using System.Linq;
using Newtonsoft.Json.Linq;
using static Sandspire.Content.AuthoredNumbers;
using static Sandspire.Content.ContentMappingInput;
using static Sandspire.Content.SkillDefinition;

namespace Sandspire.Content
{
    internal static class SkillDto
    {
        internal static SkillDefinition Map(ContentMappingInput data)
        {
            string family = Choice(data.Field("family"), "lightning", "fire", "ice", "dash", "survival");
            return data.Complete(new SkillDefinition(
                Id(data.Field("id"), char.ToUpperInvariant(family[0]) + "0[1-8]"),
                new Identity(Match(data.Field("localization_key"), LocalizationKey), family,
                    Choice(data.Field("rarity"), "common", "rare", "legendary"),
                    Id(data.Field("first_tower_id"), TowerId)),
                data.Array("levels", 3, 3).Select(Level).ToArray()));
        }

        private static LevelDefinition Level(JToken token, int index)
        {
            var data = new ContentMappingInput(token);
            int level = data.Integer("level", index + 1, index + 1);
            var effect = data.Object("effect");
            return data.Complete(effect.Complete(new LevelDefinition(level,
                Choice(effect.Field("type"), "immediate", "persistent"), Effects(effect.Object("effects")))));
        }

        private static EffectValues Effects(ContentMappingInput data)
        {
            if (data.Count == 0) throw data.Error("Supply at least one skill effect value.");
            return data.Complete(new EffectValues(
                new DamageValues(OptionalNumber(data, "damage_ratio", 0.5),
                    OptionalNumber(data, "direct_damage_multiplier", 3), OptionalNumber(data, "ratio", 1),
                    OptionalInteger(data, "count", 100)),
                new TimingValues(OptionalNumber(data, "duration_seconds", 60),
                    OptionalNumber(data, "freeze_seconds", 0.8),
                    OptionalNumber(data, "distance_units", 100), OptionalNumber(data, "speed_units_per_second", 500)),
                new ResourceValues(OptionalInteger(data, "heart_count", 6), OptionalInteger(data, "charge_count", 4),
                    OptionalInteger(data, "barrier_count", 1), OptionalNumber(data, "recharge_seconds", 60, 0.8)),
                new MarkValues(OptionalInteger(data, "burn_marks", 3), OptionalInteger(data, "chill_marks", 3),
                    OptionalInteger(data, "electric_marks", 2))));
        }

        private static double? OptionalNumber(ContentMappingInput data, string name, double max, double min = 0) =>
            data.Field(name, optional: true) is JToken token ? Number(token, min, max) : (double?)null;

        private static int? OptionalInteger(ContentMappingInput data, string name, int max) =>
            data.Field(name, optional: true) is JToken token ? Integer(token, 0, max) : (int?)null;
    }
}
