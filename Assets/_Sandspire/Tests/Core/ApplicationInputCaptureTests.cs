using System;
using NUnit.Framework;
using Sandspire.Contracts;
using Sandspire.Infrastructure;
namespace Sandspire.Tests.Core
{
    public sealed class ApplicationInputCaptureTests
    {
        private static readonly DateTimeOffset _timestamp = DateTimeOffset.UnixEpoch.AddSeconds(42);
        [Test]
        public void GuidIdGenerator_ReturnsDistinctOpaqueIds()
        {
            var generator = new GuidIdGenerator();
            var tokens = new[] { generator.NewId(), generator.NewId() };
            Assert.That(Array.Exists(tokens, string.IsNullOrWhiteSpace), Is.False);
            Assert.That(tokens, Is.Unique);
        }
        [Test]
        public void SystemUtcClock_ReturnsUtc() => Assert.That(new SystemUtcClock().UtcNow.Offset.Ticks, Is.Zero);
        [Test]
        public void Capture_PassesInjectedValuesAsRecordedInputs()
        {
            var sources = new FixedSources();
            var capture = new ApplicationInputCapture(sources, sources);
            var run = capture.CaptureRun(new RunStartRequest(73));
            Assert.That((sources.IdReads, sources.ClockReads), Is.EqualTo((1, 0)));
            var ledger = capture.CaptureLedgerRecord();
            Assert.That((sources.IdReads, sources.ClockReads), Is.EqualTo((2, 1)));
            Consume(run.Id.Value, run.Request.Seed, ledger.Id.Value, ledger.UtcTimestamp);
            Consume(run.Id.Value, run.Request.Seed, ledger.Id.Value, ledger.UtcTimestamp);
            Assert.That((sources.IdReads, sources.ClockReads), Is.EqualTo((2, 1)));
        }
        private static void Consume(string run, ulong seed, string id, DateTimeOffset utc)
            => Assert.That((run, seed, id, utc.EqualsExact(_timestamp)), Is.EqualTo(("run", 73UL, "ledger", true)));
        private sealed class FixedSources : IIdGenerator, IUtcClock
        {
            public int IdReads { get; private set; }
            public int ClockReads { get; private set; }
            public string NewId() => ++IdReads == 1 ? "run" : "ledger";
            public DateTimeOffset UtcNow { get { ClockReads++; return _timestamp; } }
        }
    }
}
