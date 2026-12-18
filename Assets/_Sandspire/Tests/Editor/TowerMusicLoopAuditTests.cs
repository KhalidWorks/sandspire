using System;
using NUnit.Framework;
using Audit = Sandspire.Editor.TowerMusicLoopAudit;

namespace Sandspire.Tests.Editor
{
    public sealed class TowerMusicLoopAuditTests
    {
        private static readonly Audit.Stem Exploration = new Audit.Stem(Audit.Role.Exploration, 44100, 44100);
        private static readonly Audit.Stem Combat = new Audit.Stem(Audit.Role.Combat, 48000, 48000);
        private static readonly Audit.Stem Intensity = new Audit.Stem(Audit.Role.Intensity, 96001, 96000);

        [Test]
        public void EqualDurationsAtDifferentRates_Pass()
        {
            var report = Audit.Audit(new[] { Exploration, Combat, new Audit.Stem(Audit.Role.Intensity, 96000, 96000) });
            Assert.That(report.MissingRoles, Is.Empty);
            Assert.That(report.Mismatches, Is.Empty);
        }

        [Test]
        public void OneSampleDifference_ReportsMismatchedPairs()
        {
            CheckMismatches(Audit.Audit(new[] { Exploration, Combat, Intensity }));
            CheckMismatches(Audit.Audit(new[] { Intensity, Exploration, Combat }));
        }

        private static void CheckMismatches(Audit.Report report)
        {
            Assert.That(report.MissingRoles, Is.Empty);
            Assert.That(report.Mismatches.Count, Is.EqualTo(2));
            CheckPair(report.Mismatches[0], Exploration, Intensity);
            CheckPair(report.Mismatches[1], Combat, Intensity);
        }

        private static void CheckPair(Audit.Mismatch pair, Audit.Stem first, Audit.Stem second)
        {
            Assert.That(pair.First.Role, Is.EqualTo(first.Role));
            Assert.That(pair.First.Samples, Is.EqualTo(first.Samples));
            Assert.That(pair.First.SampleRate, Is.EqualTo(first.SampleRate));
            Assert.That(pair.Second.Role, Is.EqualTo(second.Role));
            Assert.That(pair.Second.Samples, Is.EqualTo(second.Samples));
            Assert.That(pair.Second.SampleRate, Is.EqualTo(second.SampleRate));
        }

        [Test]
        public void MissingRoles_ReportsEachAbsentRole()
        {
            var empty = Audit.Audit(Array.Empty<Audit.Stem>());
            Assert.That(empty.MissingRoles, Is.EqualTo(new[]
                { Audit.Role.Exploration, Audit.Role.Combat, Audit.Role.Intensity }));
            Assert.That(empty.Mismatches, Is.Empty);
            var partial = Audit.Audit(new[] { Intensity, Exploration });
            Assert.That(partial.MissingRoles, Is.EqualTo(new[] { Audit.Role.Combat }));
            Assert.That(partial.Mismatches.Count, Is.EqualTo(1));
            CheckPair(partial.Mismatches[0], Exploration, Intensity);
        }

        [Test]
        public void InvalidMetadata_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => Audit.Audit(null));
            Assert.Throws<ArgumentException>(() => Audit.Audit(new[] { Exploration, Exploration }));
            AssertInvalid(new Audit.Stem(Audit.Role.Exploration, 0, 1));
            AssertInvalid(new Audit.Stem(Audit.Role.Exploration, -1, 1));
            AssertInvalid(new Audit.Stem(Audit.Role.Exploration, 1, 0));
            AssertInvalid(new Audit.Stem(Audit.Role.Exploration, 1, -1));
            AssertInvalid(new Audit.Stem((Audit.Role)(-1), 1, 1));
            AssertInvalid(new Audit.Stem((Audit.Role)3, 1, 1));
        }

        private static void AssertInvalid(Audit.Stem stem)
        {
            Assert.Throws<ArgumentException>(() => Audit.Audit(new[] { stem }));
        }
    }
}
