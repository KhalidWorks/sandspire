using System;
using System.Collections.Generic;
using NUnit.Framework;
using Sandspire.Contracts;
using Sandspire.Foundation;
using Allocations = UnityEngine.TestTools.Constraints.Is;
using Partition = Sandspire.Contracts.TypedEventBus.Partition;
namespace Sandspire.Tests.Core
{
    public sealed class TypedEventQueueTests
    {
        private enum Silent { Value }
        private readonly RoomAttemptId _attempt = new RoomAttemptId(new RoomInstanceId(new RunId("run"), 1), "attempt");
        private sealed class Log : ISimulationLog
        {
            internal SimulationCapacityOverflow Last;
            public void RecordCapacityOverflow(in SimulationCapacityOverflow item) => Last = item;
            public void RecordSimulationOverrun(double discardedSeconds) { }
        }
        private EventId Id(int step, int sequence) => new EventId(_attempt, step, sequence);
        [Test]
        public void Enqueue_RejectsOverflowWithoutDroppingAcceptedEvents()
        {
            var log = new Log();
            var bus = new TypedEventBus(log);
            var trace = new List<int>();
            bus.SubscribeQueued<int>(0, (_, value) => trace.Add(value));
            bus.BeginStep(_attempt, 1);
            foreach (var (partition, start, size) in new[] { (Partition.Combat, 0, 128), (Partition.Room, 128, 512) })
            {
                foreach (int value in System.Linq.Enumerable.Range(start, size))
                    Assert.That(bus.Enqueue(partition, value).EventSequence, Is.EqualTo(value));
                Assert.Throws<InvalidOperationException>(() => bus.Enqueue(partition, -1));
                Assert.That((log.Last.SourceId, log.Last.Capacity, log.Last.AttemptedCount),
                    Is.EqualTo(((int)partition, size, size + 1)));
            }
            bus.Flush();
            Assert.That(trace, Is.EqualTo(System.Linq.Enumerable.Range(0, 640)));
        }
        [Test]
        public void Flush_DeliversCopiedValuesInSequenceAndListenerOrder()
        {
            var bus = new TypedEventBus();
            var trace = new List<(EventId, int)>();
            bus.Prepare<Silent>();
            bus.SubscribeQueued<int>(2, (id, value) => trace.Add((id, value + 10)));
            bus.SubscribeQueued<int>(1, (id, value) => trace.Add((id, value)));
            bus.BeginStep(_attempt, 7);
            var source = 1;
            bus.Enqueue(Partition.Room, source);
            source = 2;
            Assert.That(bus.Enqueue(Partition.Combat, Silent.Value), Is.EqualTo(Id(7, 1)));
            bus.Enqueue(Partition.Combat, source);
            bus.Enqueue(Partition.Room, 3);
            Assert.That(trace, Is.Empty);
            bus.Flush();
            bus.BeginStep(_attempt, 8);
            bus.Enqueue(Partition.Combat, 4);
            bus.Flush();
            Assert.That(trace, Is.EqualTo(new[] { (Id(7, 0), 1), (Id(7, 0), 11), (Id(7, 2), 2), (Id(7, 2), 12),
                (Id(7, 3), 3), (Id(7, 3), 13), (Id(8, 0), 4), (Id(8, 0), 14) }));
        }
        [Test]
        public void Delivery_RejectsReentryAndReleasesGuard()
        {
            var bus = new TypedEventBus();
            var trace = new List<int>();
            bus.Prepare<int>();
            bus.Subscribe<int>(0, value =>
            {
                Assert.Throws<InvalidOperationException>(() => bus.Enqueue(Partition.Combat, -1));
                Assert.Throws<InvalidOperationException>(() => bus.Enqueue(Partition.Room, -1));
                Assert.Throws<InvalidOperationException>(bus.Flush);
                Assert.Throws<InvalidOperationException>(() => bus.Dispatch(-1));
                trace.Add(value);
                if (value == 1) throw new ApplicationException();
            });
            bus.BeginStep(_attempt, 1);
            Assert.Throws<ApplicationException>(() => bus.Dispatch(1));
            Assert.That(bus.Enqueue(Partition.Combat, 1).EventSequence, Is.Zero);
            Assert.That(bus.Enqueue(Partition.Room, 2).EventSequence, Is.EqualTo(1));
            Assert.Throws<ApplicationException>(bus.Flush);
            bus.Flush();
            Assert.That(trace, Is.EqualTo(new[] { 1, 1, 2 }));
        }
        [Test]
        public void Queue_SteadyStateAllocatesZeroBytes()
        {
            var bus = new TypedEventBus();
            bus.SubscribeQueued<int>(0, (_, _) => { });
            TestDelegate work = () =>
            {
                bus.BeginStep(_attempt, 1);
                bus.Enqueue(Partition.Combat, 1);
                bus.Enqueue(Partition.Room, 2);
                bus.Flush();
            };
            work();
            Assert.That((TestDelegate)(() => GC.KeepAlive(new byte[256])), Allocations.AllocatingGCMemory());
            Assert.That(work, new NUnit.Framework.Constraints.NotConstraint(Allocations.AllocatingGCMemory()));
        }
    }
}
