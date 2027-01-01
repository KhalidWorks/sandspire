using NUnit.Framework;
using Sandspire.Contracts;
using Sandspire.Foundation;
using Sandspire.Movement.Core;

namespace Sandspire.Movement.Tests
{
    public sealed class DashChargeTests
    {
        [Test]
        public void Recharge_UsesFixedStepsDuringWalkAndAir()
        {
            var bus = new TypedEventBus();
            var model = new DashModel(DashLifecycleTests.Config(0), new EntityId(DashLifecycleTests.Attempt, 0), bus);
            for (int i = 0; i < 143; i++)
            {
                model.ApplyAimCommand(SimCommand.SetWalk(WalkIntent.Left));
                model.EndStep();
            }
            Assert.That(model.Charges, Is.Zero);
            model.EndStep();
            Assert.That(model.Charges, Is.EqualTo(1));
            for (int i = 0; i < 144; i++) model.EndStep();
            Assert.That(model.Charges, Is.EqualTo(2));
            model.RefundKill();
            Assert.That(model.Charges, Is.EqualTo(2));
        }

        [Test]
        public void DistanceAndExactTickCompletion_AreDeterministic()
        {
            var bus = new TypedEventBus();
            var model = new DashModel(DashLifecycleTests.Config(), new EntityId(DashLifecycleTests.Attempt, 0), bus);
            bus.BeginStep(DashLifecycleTests.Attempt, 0);
            DashLifecycleTests.Swipe(model, 1, 2000);
            float distance = 0;
            for (int i = 0; i < 30; i++) distance += model.TakeDashMotion(out _).X;
            Assert.That(model.IsDashing, Is.False);
            Assert.That(distance, Is.EqualTo(6.5).Within(0.00001));
            bus.Flush();
        }

        [Test]
        public void ResetTraining_RejectsBufferAndRekeysSequence()
        {
            var bus = new TypedEventBus();
            var probe = new DashLifecycleTests.Probe();
            var player = new EntityId(DashLifecycleTests.Attempt, 0);
            var model = new DashModel(DashLifecycleTests.Config(), player, bus, probe);
            bus.BeginStep(DashLifecycleTests.Attempt, 0);
            DashLifecycleTests.Swipe(model, 1);
            DashLifecycleTests.Swipe(model, 2);
            bus.Flush();
            var next = new RoomAttemptId(new RoomInstanceId(new RunId("run"), 1), "b");
            model.ResetTraining(next);
            Assert.That(probe.Rejected, Is.EqualTo(new[] { 2UL }));
            bus.BeginStep(next, 0);
            DashLifecycleTests.Swipe(model, 3);
            Assert.That(model.AppliedDashId, Is.EqualTo(new DashId(next, 0)));
            bus.Flush();
        }

        [Test]
        public void Settings_ApplyAtBoundaryAndUnlimitedDoesNotDebit()
        {
            var bus = new TypedEventBus();
            var model = new DashModel(DashLifecycleTests.Config(0), new EntityId(DashLifecycleTests.Attempt, 0), bus);
            model.RequestUnlimited(true);
            Assert.That(model.IsUnlimited, Is.False);
            bus.BeginStep(DashLifecycleTests.Attempt, 0);
            model.BeginStep();
            Assert.That(model.IsUnlimited, Is.True);
            DashLifecycleTests.Swipe(model, 1);
            DashLifecycleTests.Swipe(model, 2);
            Assert.That(model.Charges, Is.Zero);
            bus.Flush();
            model.StopDash();
            bus.BeginStep(DashLifecycleTests.Attempt, 1);
            model.BeginStep();
            Assert.That(model.AppliedDashSampleId.Value, Is.EqualTo(2UL));
            Assert.That(model.Charges, Is.Zero);
            bus.Flush();
        }
    }
}
