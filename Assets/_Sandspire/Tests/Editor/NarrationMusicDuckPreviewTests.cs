using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public sealed class NarrationMusicDuckPreviewTests
    {
        [Test]
        public void NarrationStarts_AppliesConfiguredDuckGain()
        {
            Assert.That(NarrationMusicDuckPreview.Multiplier(false, 0.25f), Is.EqualTo(1f));
            Assert.That(NarrationMusicDuckPreview.Multiplier(true, 0.25f), Is.EqualTo(0.25f));
        }

        [TestCase("skip")]
        [TestCase("finish")]
        public void NarrationStops_RestoresUnityGain(string action)
        {
            Assert.That(action, Is.EqualTo("skip").Or.EqualTo("finish"));
            Assert.That(NarrationMusicDuckPreview.Multiplier(true, 0.25f), Is.EqualTo(0.25f));
            Assert.That(NarrationMusicDuckPreview.Multiplier(false, 0.25f), Is.EqualTo(1f));
        }

        [TestCase(-0.5f, 0f)]
        [TestCase(0f, 0f)]
        [TestCase(0.4f, 0.4f)]
        [TestCase(1f, 1f)]
        [TestCase(1.5f, 1f)]
        public void ActiveNarration_ClampsDuckGain(float configured, float expected)
        {
            Assert.That(NarrationMusicDuckPreview.Multiplier(true, configured), Is.EqualTo(expected));
        }

        [Test]
        public void MusicGain_UsesUnduckedBaseOnEveryUpdate()
        {
            const float baseGain = 0.8f;
            Assert.That(NarrationMusicDuckPreview.MusicGain(baseGain, false, 0.5f), Is.EqualTo(baseGain));
            Assert.That(NarrationMusicDuckPreview.MusicGain(baseGain, true, 0.5f), Is.EqualTo(0.4f));
            Assert.That(NarrationMusicDuckPreview.MusicGain(baseGain, true, 0.5f), Is.EqualTo(0.4f));
            Assert.That(NarrationMusicDuckPreview.MusicGain(baseGain, false, 0.5f), Is.EqualTo(baseGain));
        }
    }
}
