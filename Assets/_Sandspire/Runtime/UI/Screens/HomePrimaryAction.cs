namespace Sandspire.UI.Screens
{
    public static class HomePrimaryAction
    {
        public static (string Action, string TargetId) Evaluate(string resumableAttemptId, string lastAvailableTowerId)
        {
            return resumableAttemptId != null
                ? ("Resume", resumableAttemptId)
                : ("Start Tower", lastAvailableTowerId);
        }
    }
}
