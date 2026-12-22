using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public sealed class SummonedDefeatGoldAdmissionPreviewTests
    {
        [Test]
        public void SummonedStandaloneGold_IsRejected()
        {
            Assert.That(SummonedDefeatGoldAdmissionPreview.AllowsGold(true, false), Is.False);
        }

        [Test]
        public void SummonedRoomBudgetedGold_IsAdmitted()
        {
            Assert.That(SummonedDefeatGoldAdmissionPreview.AllowsGold(true, true), Is.True);
        }

        [Test]
        public void OrdinaryStandaloneGold_IsAdmitted()
        {
            Assert.That(SummonedDefeatGoldAdmissionPreview.AllowsGold(false, false), Is.True);
        }
    }
}
