using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public class VolumePercentPreviewTests
    {
        [TestCase(0, 0f)]
        [TestCase(100, 1f)]
        public void Preview_MapsEndpointsToSilenceAndUnity(int percent, float expected)
        {
            Assert.That(VolumePercentPreview.ToLinearGain(percent), Is.EqualTo(expected));
        }

        [TestCase(50, 0.5f)]
        public void Preview_MapsMidpointToHalfLinearGain(int percent, float expected)
        {
            Assert.That(VolumePercentPreview.ToLinearGain(percent), Is.EqualTo(expected));
        }

        [TestCase(-1, 0f)]
        [TestCase(int.MinValue, 0f)]
        [TestCase(101, 1f)]
        [TestCase(int.MaxValue, 1f)]
        public void Preview_ClampsOutOfRangePercentages(int percent, float expected)
        {
            Assert.That(VolumePercentPreview.ToLinearGain(percent), Is.EqualTo(expected));
        }
    }
}
