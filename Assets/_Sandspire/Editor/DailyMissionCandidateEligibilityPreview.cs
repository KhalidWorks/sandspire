using Sandspire.Foundation;
using Sandspire.Progression;

namespace Sandspire.Editor
{
    public static class DailyMissionCandidateEligibilityPreview
    {
        public static bool Evaluate(
            ContentId? tower, ContentId? weapon, ContentId[] unlockedTowers, ContentId[] ownedWeapons)
        {
            return DailyMissionCandidateEligibility.IsEligible(tower, weapon, unlockedTowers, ownedWeapons);
        }
    }
}
