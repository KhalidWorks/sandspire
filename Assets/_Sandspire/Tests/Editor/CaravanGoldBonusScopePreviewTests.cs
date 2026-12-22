using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public sealed class CaravanGoldBonusScopePreviewTests
    {
        [Test]
        public void RoomGold_IsEligible()
        {
            Assert.That(CaravanGoldBonusScopePreview.IsEligible(
                CaravanGoldBonusScopePreview.Category.Room, CaravanGoldBonusScopePreview.Currency.Gold), Is.True);
        }

        [Test]
        public void FirstClearGold_IsIneligible()
        {
            Assert.That(CaravanGoldBonusScopePreview.IsEligible(
                CaravanGoldBonusScopePreview.Category.FirstClear,
                CaravanGoldBonusScopePreview.Currency.Gold), Is.False);
        }

        [Test]
        public void RoomGems_AreIneligible()
        {
            Assert.That(CaravanGoldBonusScopePreview.IsEligible(
                CaravanGoldBonusScopePreview.Category.Room, CaravanGoldBonusScopePreview.Currency.Gems), Is.False);
        }

        [Test]
        public void MissionGold_IsIneligible()
        {
            Assert.That(CaravanGoldBonusScopePreview.IsEligible(
                CaravanGoldBonusScopePreview.Category.Mission, CaravanGoldBonusScopePreview.Currency.Gold), Is.False);
        }

        [Test]
        public void UnrecognizedInputs_AreIneligible()
        {
            Assert.That(CaravanGoldBonusScopePreview.IsEligible(
                (CaravanGoldBonusScopePreview.Category)999, CaravanGoldBonusScopePreview.Currency.Gold), Is.False);
            Assert.That(CaravanGoldBonusScopePreview.IsEligible(
                CaravanGoldBonusScopePreview.Category.Room, (CaravanGoldBonusScopePreview.Currency)999), Is.False);
        }
    }
}
