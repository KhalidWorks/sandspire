namespace Sandspire.Runs
{
    public static class EndlessSkillMilestone
    {
        public static bool IsEligible(int previousCompletedRooms, int currentCompletedRooms)
        {
            return previousCompletedRooms >= 0
                && currentCompletedRooms > 0
                && (long)currentCompletedRooms - previousCompletedRooms == 1
                && currentCompletedRooms % 3 == 0;
        }
    }
}
