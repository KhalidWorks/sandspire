using System;
using NUnit.Framework;
using Sandspire.Editor;
using Sandspire.Foundation;

namespace Sandspire.Tests.Editor
{
    public sealed class DailyMissionCandidateEligibilityPreviewTests
    {
        [Test]
        public void UnrestrictedCandidate_IsEligible()
        {
            Assert.That(DailyMissionCandidateEligibilityPreview.Evaluate(
                null, null, Array.Empty<ContentId>(), Array.Empty<ContentId>()), Is.True);
        }

        [Test]
        public void UnmetTowerRequirement_IsIneligible()
        {
            Assert.That(DailyMissionCandidateEligibilityPreview.Evaluate(
                new ContentId("T02"), new ContentId("W02"),
                new[] { new ContentId("T01") }, new[] { new ContentId("W02") }), Is.False);
        }

        [Test]
        public void UnmetWeaponRequirement_IsIneligible()
        {
            Assert.That(DailyMissionCandidateEligibilityPreview.Evaluate(
                new ContentId("T02"), new ContentId("W02"),
                new[] { new ContentId("T02") }, new[] { new ContentId("W01") }), Is.False);
        }

        [Test]
        public void SatisfiedRequirements_AreEligible()
        {
            var tower = new ContentId("T02");
            var weapon = new ContentId("W02");
            var towers = new[] { new ContentId("T01"), tower };
            var weapons = new[] { new ContentId("W01"), weapon };
            Assert.That(DailyMissionCandidateEligibilityPreview.Evaluate(tower, weapon, towers, weapons), Is.True);
            Assert.That(DailyMissionCandidateEligibilityPreview.Evaluate(
                tower, null, towers, Array.Empty<ContentId>()), Is.True);
            Assert.That(DailyMissionCandidateEligibilityPreview.Evaluate(
                null, weapon, Array.Empty<ContentId>(), weapons), Is.True);
        }

        [Test]
        public void InvalidRequirement_IsIneligible()
        {
            var invalid = default(ContentId);
            var snapshot = new[] { invalid };
            Assert.That(DailyMissionCandidateEligibilityPreview.Evaluate(
                invalid, null, snapshot, Array.Empty<ContentId>()), Is.False);
            Assert.That(DailyMissionCandidateEligibilityPreview.Evaluate(
                null, invalid, Array.Empty<ContentId>(), snapshot), Is.False);
        }
    }
}
