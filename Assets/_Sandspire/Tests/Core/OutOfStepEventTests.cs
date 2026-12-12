using System;
using System.Collections.Generic;
using NUnit.Framework;
using Sandspire.Contracts;
using Sandspire.Foundation;
using UnityEngine.TestTools.Constraints;
using AllocationIs = UnityEngine.TestTools.Constraints.Is;
using Is = NUnit.Framework.Is;
using Partition = Sandspire.Contracts.TypedEventBus.Partition;

namespace Sandspire.Tests.Core
{
    public sealed class OutOfStepEventTests
    {
        private static RoomAttemptId Attempt() => new(new RoomInstanceId(new RunId("run"), 1), "attempt");

        [Test]
        public void Payloads_PreserveCommittedValuesAndIdentity()
        {
            var bus = new TypedEventBus();
            var attempt = Attempt();
            var dash = new DashStarted(new DashId(attempt, 4), new EntityId(attempt, 1));
            var kill = new EnemyKilled(dash.DashId, new EntityId(attempt, 8), new ContentId("E01"));
            var end = new RunEnded(attempt.Room.RunId, RunOutcome.Completed);
            var trace = new List<(EventId, object)>();
            using var dashSub = bus.SubscribeQueued<DashStarted>(0, (id, copy) => trace.Add((id, copy)));
            using var killSub = bus.SubscribeQueued<EnemyKilled>(0, (id, copy) => trace.Add((id, copy)));
            using var endSub = bus.SubscribeQueued<RunEnded>(0, (id, copy) => trace.Add((id, copy)));
            bus.BeginStep(attempt, 7);
            bus.Enqueue(Partition.Combat, dash);
            bus.Enqueue(Partition.Combat, kill);
            bus.Enqueue(Partition.Room, end);
            (dash, kill, end) = (default(DashStarted), default(EnemyKilled), default(RunEnded));
            bus.Flush();
            Assert.That(trace, Is.EqualTo(new (EventId, object)[]
            {
                (new EventId(attempt, 7, 0), new DashStarted(new DashId(attempt, 4), new EntityId(attempt, 1))),
                (new EventId(attempt, 7, 1), new EnemyKilled(new DashId(attempt, 4), new EntityId(attempt, 8),
                    new ContentId("E01"))),
                (new EventId(attempt, 7, 2), new RunEnded(attempt.Room.RunId, RunOutcome.Completed))
            }));
            VerifyExternalIdentity(bus, attempt.Room.RunId);
        }

        private static void VerifyExternalIdentity(TypedEventBus bus, RunId run)
        {
            var op = new OperationId("operation");
            var txn = new TransactionId("transaction");
            var key = new RewardKey("entitlement");
            var request = new SaveRequestId("save");
            var reward = new RewardGranted(op, txn, key, (RewardKind.Gold, 20));
            var save = new SaveCompleted(request);
            var end = new RunEnded(run, RunOutcome.Withdrawn, op);
            bus.Prepare<RewardGranted>();
            var trace = new List<object>();
            bus.Prepare<SaveCompleted>();
            using var grantSub = bus.Subscribe<RewardGranted>(0, copy => trace.Add(copy));
            using var saveSub = bus.Subscribe<SaveCompleted>(0, copy => trace.Add(copy));
            using var endSub = bus.Subscribe<RunEnded>(1, copy => trace.Add(copy));
            bus.EnqueueOutOfStep(reward);
            bus.EnqueueOutOfStep(save);
            bus.EnqueueOutOfStep(end);
            (reward, save, end) = (default(RewardGranted), default(SaveCompleted), default(RunEnded));
            bus.DrainOutOfStep();
            Assert.That(trace, Is.EqualTo(new object[]
            {
                new RewardGranted(op, txn, key, (RewardKind.Gold, 20)), new SaveCompleted(request),
                new RunEnded(run, RunOutcome.Withdrawn, op)
            }));
        }

        [TestCase("no run"), TestCase("paused"), TestCase("durable save wait")]
        public void Drain_DeliversWhenRunIsAbsentOrStopped(string stoppedState)
        {
            var bus = new TypedEventBus();
            var request = new SaveRequestId(stoppedState);
            var received = new List<SaveRequestId>();
            using var stepSub = bus.SubscribeQueued<SaveCompleted>(1, (_, _) => Assert.Fail("Unexpected step."));
            using var externalSub = bus.Subscribe<SaveCompleted>(0, copy => received.Add(copy.SaveRequestId));
            bus.EnqueueOutOfStep(new SaveCompleted(request));
            Assert.That(received, Is.Empty);
            bus.DrainOutOfStep();
            bus.DrainOutOfStep();
            Assert.That(received, Is.EqualTo(new[] { request }));
        }

        [Test]
        public void Drain_PreservesFifoAndRejectsRoomOverflow()
        {
            var log = new CapacityLog();
            var bus = new TypedEventBus(log);
            var trace = new List<int>();
            bus.Prepare<int>();
            using var later = bus.Subscribe<int>(20, value => trace.Add(value * 2 + 1));
            using var earlier = bus.Subscribe<int>(10, value => trace.Add(value * 2));
            for (int i = 0; i < 512; i++) bus.EnqueueOutOfStep(i);
            Assert.Throws<InvalidOperationException>(() => bus.EnqueueOutOfStep(512));
            Assert.That((log.Count, log.Last.SourceId, log.Last.Capacity, log.Last.AttemptedCount),
                Is.EqualTo((1, (int)Partition.Room, 512, 513)));
            bus.DrainOutOfStep();
            Assert.That(trace, Has.Count.EqualTo(1024));
            for (int i = 0; i < trace.Count; i++) Assert.That(trace[i], Is.EqualTo(i));
            bus.EnqueueOutOfStep(512);
            bus.DrainOutOfStep();
            bus.DrainOutOfStep();
            Assert.That((trace.Count, trace[1024], trace[1025]), Is.EqualTo((1026, 1024, 1025)));
        }

        [Test]
        public void Dispatch_RejectsInvalidBoundaryAndReentry()
        {
            var bus = new TypedEventBus();
            var trace = new List<int>();
            var failure = new InvalidOperationException("Listener failed.");
            bus.Prepare<int>();
            using var sub = bus.Subscribe<int>(0, value =>
            {
                trace.Add(value);
                Assert.Throws<InvalidOperationException>(bus.DrainOutOfStep);
                Assert.Throws<InvalidOperationException>(() => bus.EnqueueOutOfStep(99));
                if (value == 2) throw failure;
            });
            Assert.Throws<InvalidOperationException>(() => bus.Prepare<ValueTuple<int[]>>());
            bus.BeginStep(Attempt(), 0);
            bus.Enqueue(Partition.Combat, 1);
            Assert.Throws<InvalidOperationException>(bus.DrainOutOfStep);
            Assert.Throws<InvalidOperationException>(() => bus.EnqueueOutOfStep(99));
            bus.Flush();
            bus.EnqueueOutOfStep(2);
            bus.EnqueueOutOfStep(3);
            Assert.That(Assert.Throws<InvalidOperationException>(bus.DrainOutOfStep), Is.SameAs(failure));
            bus.EnqueueOutOfStep(4);
            bus.BeginStep(Attempt(), 1);
            Assert.That(trace, Is.EqualTo(new[] { 1, 2, 3, 4 }));
            bus.Enqueue(Partition.Room, 5);
            bus.Flush();
            Assert.That(trace, Is.EqualTo(new[] { 1, 2, 3, 4, 5 }));
        }

        [Test]
        public void Drain_SteadyStateAllocatesZeroBytes()
        {
            var bus = new TypedEventBus();
            var save = new SaveCompleted(new SaveRequestId("save"));
            int delivered = 0;
            bus.Prepare<SaveCompleted>();
            using var sub = bus.Subscribe<SaveCompleted>(0, _ => delivered++);
            TestDelegate control = () => GC.KeepAlive(new byte[256]);
            TestDelegate work = () => { bus.EnqueueOutOfStep(save); bus.DrainOutOfStep(); };
            work();
            Assert.That(control, AllocationIs.AllocatingGCMemory());
            Assert.That(work, AllocationIs.Not.AllocatingGCMemory());
            Assert.That(delivered, Is.GreaterThan(1));
        }

        private sealed class CapacityLog : ISimulationLog
        {
            internal int Count;
            internal SimulationCapacityOverflow Last;
            public void RecordCapacityOverflow(in SimulationCapacityOverflow overflow) { Count++; Last = overflow; }
            public void RecordSimulationOverrun(double discardedSeconds) => Assert.Fail("Unexpected overrun.");
        }
    }
}
