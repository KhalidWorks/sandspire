using Sandspire.UI.Screens;

namespace Sandspire.Editor
{
    public static class TowerCardActionPreview
    {
        public static (string Action, string PrerequisiteKey) Evaluate(
            bool available, bool firstBossWin, string prerequisiteKey)
        {
            var result = TowerCardAction.Evaluate(available, firstBossWin, prerequisiteKey);
            return (result.Action.ToString(), result.PrerequisiteKey);
        }
    }
}
