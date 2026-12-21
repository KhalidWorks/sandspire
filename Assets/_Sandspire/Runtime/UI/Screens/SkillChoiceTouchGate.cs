namespace Sandspire.UI.Screens
{
    public sealed class SkillChoiceTouchGate
    {
        private long _openedAt;
        private bool _opened;

        public void Open(long elapsedMilliseconds)
        {
            _openedAt = elapsedMilliseconds;
            _opened = true;
        }

        public bool Accepts(long touchStartedAt)
        {
            return _opened && touchStartedAt >= _openedAt &&
                (ulong)touchStartedAt - (ulong)_openedAt >= 350UL;
        }
    }
}
