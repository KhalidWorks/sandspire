using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public sealed class DoubleRiskTowerWinPreviewTests
    {
        [Test]
        public void TwoConfirmedRiskyForksWithWin_IsEligible()
        {
            Assert.That(DoubleRiskTowerWinPreview.Evaluate((true, true, true)), Is.True);
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        public void MixedRouteWithWin_IsIneligible(bool room4Risky, bool room8Risky)
        {
            Assert.That(DoubleRiskTowerWinPreview.Evaluate((true, room4Risky, room8Risky)), Is.False);
        }

        [Test]
        public void TwoConfirmedRiskyForksWithLoss_IsIneligible()
        {
            Assert.That(DoubleRiskTowerWinPreview.Evaluate((false, true, true)), Is.False);
        }

        [Test]
        public void SeparateIncompleteAttempts_AreIneligible()
        {
            Assert.That(DoubleRiskTowerWinPreview.Evaluate((true, true, null)), Is.False);
            Assert.That(DoubleRiskTowerWinPreview.Evaluate((true, null, true)), Is.False);
        }
    }
}
