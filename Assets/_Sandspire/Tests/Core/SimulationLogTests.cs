using System; using NUnit.Framework;
using Sandspire.Foundation;
namespace Sandspire.Tests.Core {
    public sealed class SimulationLogTests {
        private sealed class Sink : ISimulationLog {
            public SimulationCapacityOverflow Overflow; public double Seconds;
            public void RecordCapacityOverflow(in SimulationCapacityOverflow overflow) => Overflow = overflow;
            public void RecordSimulationOverrun(double discardedSeconds) => Seconds = discardedSeconds;
        }
        [Test] public void SimulationLog_ReportsValuesWithoutAllocating() {
            const int source = 7, capacity = 128, attempted = 129; const double seconds = 0.025;
            var sink = new Sink(); ISimulationLog log = sink;
            var warm = new SimulationCapacityOverflow(source, capacity, attempted);
            log.RecordCapacityOverflow(in warm); log.RecordSimulationOverrun(seconds);
            long before = GC.GetAllocatedBytesForCurrentThread();
            var overflow = new SimulationCapacityOverflow(source, capacity, attempted);
            log.RecordCapacityOverflow(in overflow); log.RecordSimulationOverrun(seconds);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(allocated, Is.EqualTo(0)); Assert.That(sink.Overflow.SourceId, Is.EqualTo(source));
            Assert.That(sink.Overflow.Capacity, Is.EqualTo(capacity));
            Assert.That(sink.Overflow.AttemptedCount, Is.EqualTo(attempted));
            Assert.That(sink.Seconds, Is.EqualTo(seconds));
        }
        [Test] public void SimulationLog_CompilesInFoundation() {
            Assert.That(typeof(ISimulationLog).Assembly.GetName().Name, Is.EqualTo("Sandspire.Foundation"));
            Assert.That(typeof(SimulationCapacityOverflow).Assembly.GetName().Name,
                Is.EqualTo("Sandspire.Foundation")); }
    } }
