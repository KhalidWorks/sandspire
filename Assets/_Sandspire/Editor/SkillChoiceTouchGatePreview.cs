using Sandspire.UI.Screens;

namespace Sandspire.Editor
{
    public sealed class SkillChoiceTouchGatePreview
    {
        private readonly SkillChoiceTouchGate gate = new SkillChoiceTouchGate();

        public void Open(long elapsedMilliseconds)
        {
            gate.Open(elapsedMilliseconds);
        }

        public bool Evaluate(long touchStartedAt)
        {
            return gate.Accepts(touchStartedAt);
        }
    }
}
