using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public sealed class EndlessSkillMilestonePreviewTests
    {
        [Test]
        public void FirstMilestone_IsEligible()
        {
            Assert.That(EndlessSkillMilestonePreview.Evaluate(2, 3), Is.True);
        }

        [Test]
        public void SecondMilestone_IsEligible()
        {
            Assert.That(EndlessSkillMilestonePreview.Evaluate(5, 6), Is.True);
        }

        [TestCase(0, 1)]
        [TestCase(3, 4)]
        public void NonMilestoneCompletion_IsIneligible(int previous, int current)
        {
            Assert.That(EndlessSkillMilestonePreview.Evaluate(previous, current), Is.False);
        }

        [TestCase(0, 0)]
        [TestCase(3, 3)]
        public void UnchangedTotal_IsIneligible(int previous, int current)
        {
            Assert.That(EndlessSkillMilestonePreview.Evaluate(previous, current), Is.False);
        }

        [TestCase(-1, 0)]
        [TestCase(0, -1)]
        [TestCase(4, 3)]
        [TestCase(1, 3)]
        [TestCase(int.MinValue, int.MaxValue)]
        [TestCase(int.MaxValue, int.MinValue)]
        public void InvalidTransition_IsIneligible(int previous, int current)
        {
            Assert.That(EndlessSkillMilestonePreview.Evaluate(previous, current), Is.False);
        }
    }
}
