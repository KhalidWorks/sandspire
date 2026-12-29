using System.Collections.Generic;
using Sandspire.Foundation;

namespace Sandspire.Content
{
    public sealed class TowerDefinition
    {
        public ContentId Id { get; }
        public CampaignIdentity Metadata { get; }
        public IReadOnlyList<ContentId> Rooms { get; }
        public IReadOnlyList<BranchDefinition> Branches { get; }

        public TowerDefinition(ContentId id, CampaignIdentity metadata, ContentId[] rooms, BranchDefinition[] branches)
        {
            Id = id;
            Metadata = metadata;
            Rooms = ContentSnapshot.Copy(rooms);
            Branches = ContentSnapshot.Copy(branches);
        }

        public readonly struct CampaignIdentity
        {
            public string LocalizationKey { get; }
            public ContentId MiniBossId { get; }
            public ContentId FinalBossId { get; }

            public CampaignIdentity(string localizationKey, ContentId miniBossId, ContentId finalBossId)
            {
                LocalizationKey = localizationKey;
                MiniBossId = miniBossId;
                FinalBossId = finalBossId;
            }
        }

        public readonly struct BranchDefinition
        {
            public int AfterRoom { get; }
            public ContentId SafeRoomId { get; }
            public ContentId RiskyRoomId { get; }

            public BranchDefinition(int afterRoom, ContentId safeRoomId, ContentId riskyRoomId)
            {
                AfterRoom = afterRoom;
                SafeRoomId = safeRoomId;
                RiskyRoomId = riskyRoomId;
            }
        }
    }
}
