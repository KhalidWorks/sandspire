using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public sealed class TowerCardActionPreviewTests
    {
        [Test]
        public void Unavailable_ReturnsLockedWithPrerequisiteKey()
        {
            var result = TowerCardActionPreview.Evaluate(false, false, "tower.unlock.previous");
            Assert.That(result.Action, Is.EqualTo("Locked"));
            Assert.That(result.PrerequisiteKey, Is.EqualTo("tower.unlock.previous"));
        }

        [Test]
        public void AvailableWithoutWin_ReturnsStart()
        {
            var result = TowerCardActionPreview.Evaluate(true, false, "unused.key");
            Assert.That(result.Action, Is.EqualTo("Start"));
            Assert.That(result.PrerequisiteKey, Is.EqualTo(null));
        }

        [Test]
        public void AvailableWithWin_ReturnsEcho()
        {
            var result = TowerCardActionPreview.Evaluate(true, true, "unused.key");
            Assert.That(result.Action, Is.EqualTo("Echo"));
            Assert.That(result.PrerequisiteKey, Is.EqualTo(null));
        }

        [Test]
        public void UnavailableWithStaleWin_ReturnsLockedWithPrerequisiteKey()
        {
            var result = TowerCardActionPreview.Evaluate(false, true, "tower.unlock.stale");
            Assert.That(result.Action, Is.EqualTo("Locked"));
            Assert.That(result.PrerequisiteKey, Is.EqualTo("tower.unlock.stale"));
        }
    }
}
