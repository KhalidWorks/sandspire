using System;
using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public sealed class CosmeticGemForecastTests
    {
        [Test]
        public void PublishedOutfitForecast_MatchesGdd()
        {
            var forecast = new CosmeticGemForecast(795, 46, 180);
            Assert.That(forecast.Purchases, Is.EqualTo(4));
            Assert.That(forecast.RemainingGems, Is.EqualTo(75));
            Assert.That(forecast.MissionOnlyWeeks, Is.EqualTo(4));
            Assert.That(forecast.WeeksWithFixedGems, Is.EqualTo(0));
        }

        [Test]
        public void ExactThresholds_AreInclusive()
        {
            var exact = new CosmeticGemForecast(180, 60, 180);
            var shortByOne = new CosmeticGemForecast(179, 60, 180);
            Assert.That(exact.Purchases, Is.EqualTo(1));
            Assert.That(exact.RemainingGems, Is.EqualTo(0));
            Assert.That(exact.WeeksWithFixedGems, Is.EqualTo(0));
            Assert.That(shortByOne.Purchases, Is.EqualTo(0));
            Assert.That(shortByOne.RemainingGems, Is.EqualTo(179));
            Assert.That(shortByOne.WeeksWithFixedGems, Is.EqualTo(1));
            Assert.That(exact.MissionOnlyWeeks, Is.EqualTo(3));
            Assert.That(new CosmeticGemForecast(0, 59, 180).MissionOnlyWeeks, Is.EqualTo(4));
            Assert.That(new CosmeticGemForecast(60, 60, 180).WeeksWithFixedGems, Is.EqualTo(2));
            Assert.That(new CosmeticGemForecast(59, 60, 180).WeeksWithFixedGems, Is.EqualTo(3));
        }

        [Test]
        public void ZeroIncome_ReportsImmediateOrUnreachable()
        {
            var affordable = new CosmeticGemForecast(180, 0, 180);
            var unreachable = new CosmeticGemForecast(179, 0, 180);
            Assert.That(affordable.MissionOnlyWeeks, Is.Null);
            Assert.That(unreachable.MissionOnlyWeeks, Is.Null);
            Assert.That(affordable.WeeksWithFixedGems, Is.EqualTo(0));
            Assert.That(unreachable.WeeksWithFixedGems, Is.Null);
        }

        [TestCase(-1, 0, 1, "fixedGems")]
        [TestCase(0, -1, 1, "weeklyIncome")]
        [TestCase(0, 0, 0, "price")]
        [TestCase(0, 0, -1, "price")]
        public void InvalidGemInputs_ThrowArgumentOutOfRange(int fixedGems, int income, int price, string parameter)
        {
            var error = Assert.Throws<ArgumentOutOfRangeException>(
                () => new CosmeticGemForecast(fixedGems, income, price));
            Assert.That(error.ParamName, Is.EqualTo(parameter));
        }

        [Test]
        public void MaximumInputs_PreserveExactResults()
        {
            var almost = new CosmeticGemForecast(0, int.MaxValue - 1, int.MaxValue);
            var single = new CosmeticGemForecast(0, 1, int.MaxValue);
            Assert.That(almost.MissionOnlyWeeks, Is.EqualTo(2));
            Assert.That(almost.WeeksWithFixedGems, Is.EqualTo(2));
            Assert.That(single.MissionOnlyWeeks, Is.EqualTo(int.MaxValue));
            Assert.That(single.WeeksWithFixedGems, Is.EqualTo(int.MaxValue));
        }
    }
}
