using Sandspire.UI.Screens;

namespace Sandspire.Editor
{
    public sealed class SkillChoiceTouchGatePreview
    {
        private readonly SkillChoiceTouchGate _gate = new SkillChoiceTouchGate();

        public void Open(long elapsedMilliseconds)
        {
            _gate.Open(elapsedMilliseconds);
        }

        public bool Evaluate(long touchStartedAt)
        {
            return _gate.Accepts(touchStartedAt);
        }
    }
}
