using Sandspire.UI.Screens;

namespace Sandspire.Editor
{
    public static class HomePrimaryActionPreview
    {
        public static (string Action, string TargetId) Evaluate(string resumableAttemptId, string lastAvailableTowerId)
        {
            return HomePrimaryAction.Evaluate(resumableAttemptId, lastAvailableTowerId);
        }
    }
}
