using System;
using NUnit.Framework;
using Sandspire.Foundation;

namespace Sandspire.Tests.Core
{
    public sealed class DeterministicShuffleTests
    {
        [Test]
        public void Shuffle_MatchesSeededPermutationsInPlace()
        {
            var first = new[] { 0, 1, 2, 3, 4 };
            var firstRng = new DeterministicRng(0UL);
            DeterministicShuffle.Shuffle(first, firstRng);
            Assert.That(first, Is.EqualTo(new[] { 2, 3, 1, 4, 0 }));
            Assert.That(firstRng.NextUInt64(), Is.EqualTo(0x1B39896A51A8749BUL));

            var repeat = new[] { 0, 1, 2, 3, 4 };
            var repeatRng = new DeterministicRng(0UL);
            DeterministicShuffle.Shuffle(repeat, repeatRng);
            Assert.That(repeat, Is.EqualTo(new[] { 2, 3, 1, 4, 0 }));
            Assert.That(repeatRng.NextUInt64(), Is.EqualTo(0x1B39896A51A8749BUL));

            var rejection = new[] { 0, 1, 2 };
            var rejectionRng = new DeterministicRng(0x61C8864680B583EBUL);
            DeterministicShuffle.Shuffle(rejection, rejectionRng);
            Assert.That(rejection, Is.EqualTo(new[] { 2, 0, 1 }));
            Assert.That(rejectionRng.NextUInt64(), Is.EqualTo(0x06C45D188009454FUL));
        }

        [Test]
        public void Shuffle_EmptyAndSingletonPreserveRngState()
        {
            var empty = Array.Empty<int>();
            var emptyRng = new DeterministicRng(0UL);
            DeterministicShuffle.Shuffle(empty, emptyRng);
            Assert.That(empty, Is.EqualTo(Array.Empty<int>()));
            Assert.That(emptyRng.NextUInt64(), Is.EqualTo(0xE220A8397B1DCDAFUL));

            var singleton = new[] { 7 };
            var singletonRng = new DeterministicRng(0UL);
            DeterministicShuffle.Shuffle(singleton, singletonRng);
            Assert.That(singleton, Is.EqualTo(new[] { 7 }));
            Assert.That(singletonRng.NextUInt64(), Is.EqualTo(0xE220A8397B1DCDAFUL));
        }

        [Test]
        public void Shuffle_NullArrayThrowsWithoutDrawing()
        {
            var rng = new DeterministicRng(0UL);
            var error = Assert.Throws<ArgumentNullException>(() => DeterministicShuffle.Shuffle<int>(null, rng));
            Assert.That(error.ParamName, Is.EqualTo("items"));
            Assert.That(rng.NextUInt64(), Is.EqualTo(0xE220A8397B1DCDAFUL));
        }

        [Test]
        public void Shuffle_NullRngThrowsWithoutMutation()
        {
            AssertNullRng(Array.Empty<int>(), Array.Empty<int>());
            AssertNullRng(new[] { 7 }, new[] { 7 });
            AssertNullRng(new[] { 0, 1, 2 }, new[] { 0, 1, 2 });
        }

        private static void AssertNullRng(int[] items, int[] expected)
        {
            var error = Assert.Throws<ArgumentNullException>(() => DeterministicShuffle.Shuffle(items, null));
            Assert.That(error.ParamName, Is.EqualTo("rng"));
            Assert.That(items, Is.EqualTo(expected));
        }
    }
}
