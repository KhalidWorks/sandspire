namespace Sandspire.UI.Screens
{
    public sealed class SkillChoiceTouchGate
    {
        private long openedAt;
        private bool opened;

        public void Open(long elapsedMilliseconds)
        {
            openedAt = elapsedMilliseconds;
            opened = true;
        }

        public bool Accepts(long touchStartedAt)
        {
            return opened && touchStartedAt >= openedAt &&
                (ulong)touchStartedAt - (ulong)openedAt >= 350UL;
        }
    }
}
