using System;
using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public class MissionResetSchedulePreviewTests
    {
        [Test]
        public void ExactRollover_ReturnsFollowingOccurrences()
        {
            var input = Utc(2026, 12, 21);
            AssertResets(input, Utc(2026, 12, 22), Utc(2026, 12, 28));
        }

        [Test]
        public void SundayBeforeMidnight_ReturnsMondayForBothResets()
        {
            var monday = Utc(2026, 12, 21);
            AssertResets(monday.AddTicks(-1), monday, monday);
        }

        [Test]
        public void EquivalentOffsets_ReturnIdenticalUtcResets()
        {
            var input = Utc(2026, 12, 20).AddHours(23);
            var daily = Utc(2026, 12, 21);
            var weekly = Utc(2026, 12, 21);
            AssertResets(input, daily, weekly);
            AssertResets(input.ToOffset(TimeSpan.FromHours(3)), daily, weekly);
            AssertResets(input.ToOffset(TimeSpan.FromHours(-5)), daily, weekly);
        }

        private static DateTimeOffset Utc(int year, int month, int day)
        {
            return new DateTimeOffset(year, month, day, 0, 0, 0, TimeSpan.Zero);
        }

        private static void AssertResets(DateTimeOffset input, DateTimeOffset daily, DateTimeOffset weekly)
        {
            var result = MissionResetSchedulePreview.Evaluate(input);
            Assert.That(result.Daily, Is.EqualTo(daily));
            Assert.That(result.Weekly, Is.EqualTo(weekly));
            Assert.That(result.Daily, Is.GreaterThan(input));
            Assert.That(result.Weekly, Is.GreaterThan(input));
            Assert.That(result.Daily.Offset, Is.EqualTo(TimeSpan.Zero));
            Assert.That(result.Weekly.Offset, Is.EqualTo(TimeSpan.Zero));
        }
    }
}
