using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public sealed class SubtitleCuePreviewTests
    {
        [Test]
        public void AdjacentCues_UseHalfOpenIntervals()
        {
            var cues = new[] { (1.0, 2.0, "first"), (2.0, 3.0, "second") };

            Assert.That(SubtitleCuePreview.Find(true, 1.0, cues), Is.EqualTo("first"));
            Assert.That(SubtitleCuePreview.Find(true, 1.5, cues), Is.EqualTo("first"));
            Assert.That(SubtitleCuePreview.Find(true, 2.0, cues), Is.EqualTo("second"));
            Assert.That(SubtitleCuePreview.Find(true, 2.5, cues), Is.EqualTo("second"));
        }

        [Test]
        public void OutsideCueIntervals_ReturnsNoKey()
        {
            var empty = new (double, double, string)[0];
            var cues = new[] { (1.0, 2.0, "first"), (3.0, 4.0, "second") };

            Assert.That(SubtitleCuePreview.Find(true, 1.0, empty), Is.Null);
            Assert.That(SubtitleCuePreview.Find(true, 0.5, cues), Is.Null);
            Assert.That(SubtitleCuePreview.Find(true, 2.0, cues), Is.Null);
            Assert.That(SubtitleCuePreview.Find(true, 2.5, cues), Is.Null);
            Assert.That(SubtitleCuePreview.Find(true, 4.0, cues), Is.Null);
            Assert.That(SubtitleCuePreview.Find(true, 5.0, cues), Is.Null);
        }

        [Test]
        public void SubtitlesDisabled_ReturnsNoKeyDuringCue()
        {
            var cues = new[] { (1.0, 2.0, "first") };
            Assert.That(SubtitleCuePreview.Find(false, 1.5, cues), Is.Null);
        }

        [Test]
        public void BackwardSeek_ResolvesEarlierCue()
        {
            var cues = new[] { (1.0, 2.0, "first"), (3.0, 4.0, "second") };
            Assert.That(SubtitleCuePreview.Find(true, 3.5, cues), Is.EqualTo("second"));
            Assert.That(SubtitleCuePreview.Find(true, 1.5, cues), Is.EqualTo("first"));
        }
    }
}
