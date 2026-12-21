namespace Sandspire.UI.Screens
{
    public static class TowerCardAction
    {
        public enum Action
        {
            Locked,
            Start,
            Echo
        }

        public readonly struct Result
        {
            public Result(Action action, string prerequisiteKey)
            {
                Action = action;
                PrerequisiteKey = prerequisiteKey;
            }

            public Action Action { get; }
            public string PrerequisiteKey { get; }
        }

        public static Result Evaluate(bool available, bool firstBossWin, string prerequisiteKey)
        {
            if (!available)
                return new Result(Action.Locked, prerequisiteKey);
            return new Result(firstBossWin ? Action.Echo : Action.Start, null);
        }
    }
}
