using System.Linq;
using Newtonsoft.Json.Linq;
using static Sandspire.Content.ContentMappingInput;
using static Sandspire.Content.TowerDefinition;

namespace Sandspire.Content
{
    internal static class TowerDto
    {
        internal static TowerDefinition Map(ContentMappingInput data) => data.Complete(new TowerDefinition(
            Id(data.Field("id"), TowerId),
            new CampaignIdentity(Match(data.Field("localization_key"), LocalizationKey),
                Id(data.Field("mini_boss_id"), "M(0[1-9]|10)"), Id(data.Field("final_boss_id"), "B(0[1-9]|10)")),
            data.Array("rooms", 12, 12).Select(token => Id(token, RoomId)).ToArray(),
            data.Array("branches", 2, 2).Select(Branch).ToArray()));

        private static BranchDefinition Branch(JToken token, int index)
        {
            var data = new ContentMappingInput(token);
            int afterRoom = index == 0 ? 4 : 8;
            return data.Complete(new BranchDefinition(data.Integer("after_room", afterRoom, afterRoom),
                Id(data.Field("safe_room_id"), RoomId), Id(data.Field("risky_room_id"), RoomId)));
        }
    }
}
