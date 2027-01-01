using System.Collections.Generic;
using NUnit.Framework;
using Sandspire.Contracts;
using Sandspire.Foundation;
using Sandspire.Movement.Core;

namespace Sandspire.Movement.Tests
{
    public sealed class DashLifecycleTests
    {
        internal static RoomAttemptId Attempt => new RoomAttemptId(new RoomInstanceId(new RunId("run"), 1), "a");
        internal static DashConfig Config(int charges = 2) =>
            new DashConfig(26, (1.5, 6.5), (0.04, 0.35), ((charges, 2), (1.2, 1)));
        internal static SimCommand Tag(SimCommand command, ulong id) => command.WithSampleId(new InputSampleId(id));
        internal static void Swipe(DashModel model, ulong id, short x = 200, short y = 0)
        {
            model.ApplyAimCommand(Tag(SimCommand.AimStart(x, y), id));
            model.ApplyAimCommand(Tag(SimCommand.AimRelease(x, y), id));
        }

        [Test]
        public void PromotionAndCancel_PreserveAimSampleWithoutSpending()
        {
            var model = new DashModel(Config(0), new EntityId(Attempt, 0), new TypedEventBus());
            model.ApplyAimCommand(Tag(SimCommand.SetWalk(WalkIntent.Neutral), 1));
            model.ApplyAimCommand(Tag(SimCommand.AimStart(200, 0), 1));
            Assert.That(model.IsAiming, Is.True);
            Assert.That(model.AppliedAimSampleId.Value, Is.EqualTo(1UL));
            model.ApplyAimCommand(Tag(SimCommand.AimUpdate(300, 100), 2));
            Assert.That(model.AimY, Is.EqualTo(100));
            model.ApplyAimCommand(Tag(SimCommand.AimCancel(), 3));
            Assert.That(model.IsAiming, Is.False);
            Assert.That(model.AppliedAimSampleId.Value, Is.EqualTo(3UL));
            Assert.That(model.Charges, Is.Zero);
            Assert.That(model.IsDashing, Is.False);
        }

        [Test]
        public void BufferedRelease_LatestValidStartsAtFirstEligibleBoundary()
        {
            var bus = new TypedEventBus();
            var probe = new Probe();
            var model = new DashModel(Config(), new EntityId(Attempt, 0), bus, probe);
            bus.BeginStep(Attempt, 0);
            model.BeginStep();
            Swipe(model, 1);
            Swipe(model, 2);
            Swipe(model, 3, 0, 1000);
            Swipe(model, 4, 0);
            model.BeginStep();
            Assert.That(model.Charges, Is.EqualTo(1));
            Assert.That(model.AppliedDashSampleId.Value, Is.EqualTo(1UL));
            Assert.That(probe.Replaced, Is.EqualTo(new[] { (2UL, 3UL) }));
            Assert.That(probe.Rejected, Is.EqualTo(new[] { 4UL }));
            bus.Flush();
            model.StopDash();
            bus.BeginStep(Attempt, 1);
            model.BeginStep();
            Assert.That(model.AppliedDashSampleId.Value, Is.EqualTo(3UL));
            Assert.That(model.DashVelocity.Y, Is.GreaterThan(0));
            Assert.That(model.Charges, Is.Zero);
            Assert.That(probe.Releases, Is.EqualTo(new[] { 1UL, 3UL }));
            bus.Flush();
        }

        [Test]
        public void ReleaseRejection_ResolvesLowChargeAndLifecycleDropOnce()
        {
            var bus = new TypedEventBus();
            var probe = new Probe();
            var model = new DashModel(Config(1), new EntityId(Attempt, 0), bus, probe);
            bus.BeginStep(Attempt, 0);
            Swipe(model, 1);
            Swipe(model, 2);
            bus.Flush();
            model.StopDash();
            bus.BeginStep(Attempt, 1);
            model.BeginStep();
            Swipe(model, 3);
            Assert.That(probe.Rejected, Is.EqualTo(new[] { 2UL, 3UL }));
            model.RequestUnlimited(true);
            model.BeginStep();
            Swipe(model, 4);
            Swipe(model, 5);
            model.ClearPendingInput();
            model.ClearPendingInput();
            Assert.That(probe.Rejected, Is.EqualTo(new[] { 2UL, 3UL, 5UL }));
            Assert.That(model.Charges, Is.Zero);
            bus.Flush();
        }

        [Test]
        public void DashStart_CommitsChargeAndCorrelatesEffectAndEvent()
        {
            var bus = new TypedEventBus();
            var probe = new Probe();
            var model = new DashModel(Config(), new EntityId(Attempt, 0), bus, probe);
            var seen = new List<DashId>();
            using var subscription = bus.SubscribeQueued<DashStarted>(0, (_, e) =>
            {
                Assert.That(model.Charges, Is.EqualTo(1));
                Assert.That(model.IsDashing, Is.True);
                seen.Add(e.DashId);
            });
            bus.BeginStep(Attempt, 0);
            Swipe(model, 7);
            model.ApplyAimCommand(Tag(SimCommand.AimStart(10, 0), 8));
            model.ApplyAimCommand(Tag(SimCommand.AimCancel(), 9));
            bus.Flush();
            Assert.That(seen, Is.EqualTo(new[] { new DashId(Attempt, 0) }));
            Assert.That(model.AppliedDashSampleId.Value, Is.EqualTo(7UL));
            Assert.That(probe.Releases, Is.EqualTo(new[] { 7UL }));
            Assert.That(model.TakeDashMotion(out _).X, Is.GreaterThan(0));
        }

        internal sealed class Probe : IMeasurementProbe
        {
            internal readonly List<ulong> Releases = new List<ulong>();
            internal readonly List<ulong> Rejected = new List<ulong>();
            internal readonly List<(ulong, ulong)> Replaced = new List<(ulong, ulong)>();
            public void MarkApplied(InputSampleId id, SimCommandKind kind)
            {
                if (kind == SimCommandKind.AimRelease) Releases.Add(id.Value);
            }
            public void MarkRejected(InputSampleId id, SimCommandKind kind) => Rejected.Add(id.Value);
            public void MarkReplaced(InputSampleId oldId, InputSampleId newId) =>
                Replaced.Add((oldId.Value, newId.Value));
            public void MarkCaptured(InputSampleId id) { }
            public void MarkPresented(InputSampleId id) { }
            public void MarkStepBegin(RoomAttemptId attempt, int step) { }
            public void MarkStepEnd(RoomAttemptId attempt, int step) { }
        }
    }
}
