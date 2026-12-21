using Sandspire.Runs;

namespace Sandspire.Editor
{
    public static class EndlessSkillMilestonePreview
    {
        public static bool Evaluate(int previousCompletedRooms, int currentCompletedRooms)
        {
            return EndlessSkillMilestone.IsEligible(previousCompletedRooms, currentCompletedRooms);
        }
    }
}
