using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public sealed class SkillChoiceTouchGatePreviewTests
    {
        [Test]
        public void TouchStartedAt349Ms_RejectsAfterThreshold()
        {
            var gate = new SkillChoiceTouchGatePreview();
            gate.Open(1000);
            long touchStartedAt = 1349;
            long releasedAt = 1400;
            Assert.That(releasedAt > 1350, Is.True);
            Assert.That(gate.Evaluate(touchStartedAt), Is.False);
        }

        [Test]
        public void TouchStartedAt350Ms_Accepts()
        {
            var gate = new SkillChoiceTouchGatePreview();
            gate.Open(1000);
            Assert.That(gate.Evaluate(1350), Is.True);
        }

        [Test]
        public void TouchAlreadyDownOnOpen_RejectsAfterThreshold()
        {
            var gate = new SkillChoiceTouchGatePreview();
            long touchStartedAt = 999;
            gate.Open(1000);
            long releasedAt = 1400;
            Assert.That(releasedAt > 1350, Is.True);
            Assert.That(gate.Evaluate(touchStartedAt), Is.False);
        }

        [Test]
        public void PanelReopened_RestartsTouchLockout()
        {
            var gate = new SkillChoiceTouchGatePreview();
            gate.Open(1000);
            Assert.That(gate.Evaluate(1350), Is.True);
            gate.Open(1500);
            Assert.That(gate.Evaluate(1350), Is.False);
            Assert.That(gate.Evaluate(1850), Is.True);
        }
    }
}
