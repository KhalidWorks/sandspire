using System.Linq;
using Newtonsoft.Json.Linq;
using static Sandspire.Content.BossDefinition;
using static Sandspire.Content.ContentMappingInput;

namespace Sandspire.Content
{
    internal static class BossDto
    {
        internal static BossDefinition Map(ContentMappingInput data)
        {
            var id = Id(data.Field("id"), "[MB](0[1-9]|10)");
            int minimumPhases = id.Value[0] == 'B' ? 3 : 1;
            return data.Complete(new BossDefinition(id,
                new Identity(Id(data.Field("tower_id"), TowerId),
                    Match(data.Field("localization_key"), LocalizationKey)),
                new DurabilitySettings(data.Integer("base_sword_hits", 6, 24), data.Number("exposure_seconds", 1, 60)),
                data.Array("phases", minimumPhases, 3).Select(Phase).ToArray()));
        }

        private static PhaseDefinition Phase(JToken token)
        {
            var data = new ContentMappingInput(token);
            return data.Complete(new PhaseDefinition(data.Number("start_health_fraction", 0, 1),
                data.Array("attack_patterns", 1).Select(Attack).ToArray()));
        }

        private static AttackPattern Attack(JToken token)
        {
            var data = new ContentMappingInput(token);
            string type = Choice(data.Field("type"), "melee", "ranged", "charge", "area", "summon");
            var parameters = data.Object("parameters");
            return data.Complete(parameters.Complete(new AttackPattern(type,
                parameters.Number("telegraph_seconds", 0, 60), parameters.Number("recovery_seconds", 0, 60))));
        }
    }
}
