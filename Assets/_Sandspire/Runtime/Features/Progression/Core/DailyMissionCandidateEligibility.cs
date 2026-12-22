using System;
using Sandspire.Foundation;

namespace Sandspire.Progression
{
    public static class DailyMissionCandidateEligibility
    {
        public static bool IsEligible(
            ContentId? tower, ContentId? weapon, ContentId[] unlockedTowers, ContentId[] ownedWeapons)
        {
            return MeetsRequirement(tower, unlockedTowers) && MeetsRequirement(weapon, ownedWeapons);
        }

        private static bool MeetsRequirement(ContentId? requirement, ContentId[] snapshot)
        {
            return !requirement.HasValue ||
                (requirement.Value.IsValid && Array.IndexOf(snapshot, requirement.Value) >= 0);
        }
    }
}
