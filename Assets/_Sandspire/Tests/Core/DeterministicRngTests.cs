using System;
using NUnit.Framework;
using Sandspire.Foundation;

namespace Sandspire.Tests.Core
{
    public sealed class DeterministicRngTests
    {
        [TestCase(0UL, 0xE220A8397B1DCDAFUL, 0x6E789E6AA1B965F4UL, 0x06C45D188009454FUL)]
        [TestCase(ulong.MaxValue, 0xE4D971771B652C20UL, 0xE99FF867DBF682C9UL, 0x382FF84CB27281E9UL)]
        public void NextUInt64_MatchesVersionOneReferenceVectors(ulong seed, ulong first, ulong second, ulong third)
        {
            Assert.That(DeterministicRng.AlgorithmVersion, Is.EqualTo(1));

            var rng = new DeterministicRng(seed);
            Assert.That(rng.NextUInt64(), Is.EqualTo(first));
            Assert.That(rng.NextUInt64(), Is.EqualTo(second));
            Assert.That(rng.NextUInt64(), Is.EqualTo(third));
        }

        [Test]
        public void DeriveSeeds_MatchVersionOneReferenceVectors()
        {
            AssertSeeds(0UL, 0, 0x48218226FF3CD4BFUL,
                0x2AEA2EC8299DF491UL, 0x5E1B26E5D41A8C17UL, 0xDD6803090CD318DFUL, 0x49DC66A3D7CF8762UL);
            AssertSeeds(0UL, 1, 0xDCE423FC82C0D5B8UL,
                0x2C51BC4519C07F4FUL, 0xB004183680A353DCUL, 0x7C27A119A8B5CC8EUL, 0x481C57236CB7EB54UL);
            AssertSeeds(ulong.MaxValue, int.MaxValue, 0x7473287C2994AEE1UL,
                0x377961C2E3D33671UL, 0x2A3C2A42103C5000UL, 0x319972D4B5BBC51BUL, 0x7B7E420FCC87162FUL);
        }

        [Test]
        public void DeriveSeeds_RejectInvalidInputs()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => DeterministicRng.DeriveRoomSeed(0UL, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => DeterministicRng.DeriveStreamSeed(0UL, (RoomRngStream)0));
            Assert.Throws<ArgumentOutOfRangeException>(() => DeterministicRng.DeriveStreamSeed(0UL, (RoomRngStream)5));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void RoomStreams_RestartAndRemainIndependent(int extraDrawStream)
        {
            ulong roomSeed = DeterministicRng.DeriveRoomSeed(123UL, 7);
            var original = CreateStreams(roomSeed);
            var restarted = CreateStreams(roomSeed);

            AssertMatchingDraws(original, restarted);
            AssertMatchingDraws(original, restarted);

            var reference = CreateStreams(roomSeed);
            var interleaved = CreateStreams(roomSeed);
            for (int round = 0; round < 2; round++)
            {
                for (int stream = 0; stream < interleaved.Length; stream++)
                {
                    interleaved[extraDrawStream].NextUInt64();
                    if (stream == extraDrawStream)
                        continue;

                    Assert.That(interleaved[stream].NextUInt64(), Is.EqualTo(reference[stream].NextUInt64()));
                }
            }
        }

        private static void AssertSeeds(ulong runSeed, int roomIndex, ulong expectedRoom, params ulong[] streams)
        {
            ulong roomSeed = DeterministicRng.DeriveRoomSeed(runSeed, roomIndex);
            Assert.That(roomSeed, Is.EqualTo(expectedRoom));
            Assert.That(DeterministicRng.DeriveStreamSeed(roomSeed, RoomRngStream.Templates), Is.EqualTo(streams[0]));
            Assert.That(DeterministicRng.DeriveStreamSeed(roomSeed, RoomRngStream.Enemies), Is.EqualTo(streams[1]));
            Assert.That(DeterministicRng.DeriveStreamSeed(roomSeed, RoomRngStream.Skills), Is.EqualTo(streams[2]));
            Assert.That(DeterministicRng.DeriveStreamSeed(roomSeed, RoomRngStream.Rewards), Is.EqualTo(streams[3]));
        }

        private static DeterministicRng[] CreateStreams(ulong roomSeed)
        {
            return new[]
            {
                new DeterministicRng(DeterministicRng.DeriveStreamSeed(roomSeed, RoomRngStream.Templates)),
                new DeterministicRng(DeterministicRng.DeriveStreamSeed(roomSeed, RoomRngStream.Enemies)),
                new DeterministicRng(DeterministicRng.DeriveStreamSeed(roomSeed, RoomRngStream.Skills)),
                new DeterministicRng(DeterministicRng.DeriveStreamSeed(roomSeed, RoomRngStream.Rewards))
            };
        }

        private static void AssertMatchingDraws(DeterministicRng[] original, DeterministicRng[] restarted)
        {
            for (int stream = 0; stream < original.Length; stream++)
                Assert.That(restarted[stream].NextUInt64(), Is.EqualTo(original[stream].NextUInt64()));
        }
    }
}
