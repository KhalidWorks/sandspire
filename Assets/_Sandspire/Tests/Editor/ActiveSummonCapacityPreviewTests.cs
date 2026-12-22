using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public sealed class ActiveSummonCapacityPreviewTests
    {
        [TestCase(0, 6, 6)]
        [TestCase(2, 1, 1)]
        [TestCase(2, 0, 0)]
        public void RequestWithinCapacity_AdmitsRequestedCount(int active, int requested, int expected)
        {
            Assert.That(ActiveSummonCapacityPreview.Evaluate(active, requested), Is.EqualTo(expected));
        }

        [TestCase(4, 5, 2)]
        [TestCase(4, int.MaxValue, 2)]
        public void RequestExceedsRemainingCapacity_AdmitsOnlyRemainingSlots(int active, int requested, int expected)
        {
            Assert.That(ActiveSummonCapacityPreview.Evaluate(active, requested), Is.EqualTo(expected));
        }

        [Test]
        public void AtCapacity_AdmitsZero()
        {
            Assert.That(ActiveSummonCapacityPreview.Evaluate(6, 1), Is.EqualTo(0));
        }

        [TestCase(-1, 1)]
        [TestCase(7, 1)]
        [TestCase(3, -1)]
        [TestCase(int.MinValue, 1)]
        [TestCase(3, int.MinValue)]
        public void InvalidCounts_AdmitZero(int active, int requested)
        {
            Assert.That(ActiveSummonCapacityPreview.Evaluate(active, requested), Is.EqualTo(0));
        }
    }
}
