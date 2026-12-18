using System;
using NUnit.Framework;
using Sandspire.Foundation;

namespace Sandspire.Tests.Core
{
    public sealed class BoundedRandomDrawTests
    {
        [TestCase(1, 0, 0, 0)]
        [TestCase(3, 1, 0, 1)]
        [TestCase(16, 15, 4, 15)]
        [TestCase(int.MaxValue, 1063198245, 2125112010, 227671936)]
        public void NextInt_MatchesPinnedVectors(int bound, int first, int second, int third)
        {
            var rng = new DeterministicRng(0UL);
            AssertDraw(rng, bound, first);
            AssertDraw(rng, bound, second);
            AssertDraw(rng, bound, third);
            Assert.That(rng.NextUInt64(), Is.EqualTo(0xF88BB8A8724C81ECUL));
        }

        [Test]
        public void NextInt_RejectsBelowCutoff()
        {
            const ulong seed = 0x61C8864680B583EBUL;
            var reference = new DeterministicRng(seed);
            Assert.That(reference.NextUInt64(), Is.EqualTo(0UL));
            var rng = new DeterministicRng(seed);
            Assert.That(BoundedRandomDraw.NextInt(rng, 3), Is.EqualTo(1));
            Assert.That(rng.NextUInt64(), Is.EqualTo(0x6E789E6AA1B965F4UL));
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(int.MinValue)]
        public void NextInt_NonpositiveBoundPreservesState(int bound)
        {
            var rng = new DeterministicRng(0UL);
            var error = Assert.Throws<ArgumentOutOfRangeException>(() => BoundedRandomDraw.NextInt(rng, bound));
            Assert.That(error.ParamName, Is.EqualTo("exclusiveUpperBound"));
            Assert.That(rng.NextUInt64(), Is.EqualTo(0xE220A8397B1DCDAFUL));
        }

        [Test]
        public void NextInt_NullRngThrows()
        {
            var error = Assert.Throws<ArgumentNullException>(() => BoundedRandomDraw.NextInt(null, 1));
            Assert.That(error.ParamName, Is.EqualTo("rng"));
        }

        private static void AssertDraw(DeterministicRng rng, int bound, int expected)
        {
            int result = BoundedRandomDraw.NextInt(rng, bound);
            Assert.That(result, Is.EqualTo(expected));
            Assert.That(result, Is.InRange(0, bound - 1));
        }
    }
}
