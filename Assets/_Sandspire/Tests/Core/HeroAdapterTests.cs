using NUnit.Framework;
using Sandspire.Contracts;
using Sandspire.Foundation;
using Sandspire.Gameplay.Unity;
using UnityEngine;
namespace Sandspire.Tests.Core {
    public sealed class HeroAdapterTests {
        private sealed class Log : ISimulationLog {
            public void RecordCapacityOverflow(in SimulationCapacityOverflow overflow) { }
            public void RecordSimulationOverrun(double discardedSeconds) { }
        }
        [Test] public void ZeroStepFrame_PreservesCompletedSnapshotsAndBounds() {
            var go = new GameObject("Hero");
            try { var plane = new Pose(new Vector3(10, 20, 30), Quaternion.identity);
                var body = go.AddComponent<BoxCollider>(); body.center = new Vector3(1, 2, 0);
                var adapter = go.AddComponent<HeroAdapter>(); adapter.Initialize(go.transform, body, plane);
                var previous = new MotorSnapshot(new Vec2(1, 2), default, MotorSnapshot.Motion.Dashing, default);
                var current = new MotorSnapshot(new Vec2(3, 4), default, MotorSnapshot.Motion.Airborne, default);
                var clock = new FixedStepClock(new Log());
                adapter.ApplySnapshots(new MotorRenderSnapshots(previous, current, clock.InterpolationFraction));
                var bounds = adapter.ReadCollisionBounds();
                Assert.That(clock.Advance(FixedStepClock.StepSeconds * 0.5), Is.EqualTo(0));
                adapter.ApplySnapshots(new MotorRenderSnapshots(previous, current, clock.InterpolationFraction));
                Assert.That(adapter.Snapshots.Previous.Position, Is.EqualTo(previous.Position));
                Assert.That(adapter.Snapshots.Current.Position, Is.EqualTo(current.Position));
                Assert.That(adapter.Snapshots.InterpolationFraction, Is.EqualTo(0.5));
                Assert.That(adapter.ReadCollisionBounds(), Is.EqualTo(bounds));
                Assert.That(bounds.Min, Is.EqualTo(new Vec2(3.5f, 5.5f)));
                Assert.That(bounds.Max, Is.EqualTo(new Vec2(4.5f, 6.5f)));
                Assert.That(go.transform.position, Is.EqualTo(new Vector3(13, 24, 30)));
            } finally { Object.DestroyImmediate(go); } }
        [Test] public void CompletedSnapshots_PreserveDashAttributionUntilReset() { var go = new GameObject("Hero");
            try { var adapter = go.AddComponent<HeroAdapter>();
                adapter.Initialize(go.transform, Pose.identity, (new Vec2(-1, -2), new Vec2(1, 2)));
                var id = new DashId(new RoomAttemptId(new RoomInstanceId(new RunId("run"), 1), "entry"), 1);
                var first = new MotorSnapshot(default, default, MotorSnapshot.Motion.Dashing,
                    (id, new InputSampleId(7)));
                var terminal = new MotorSnapshot(default, default, MotorSnapshot.Motion.Airborne,
                    (id, new InputSampleId(8)));
                adapter.ApplySnapshots(new MotorRenderSnapshots(first, first, 0));
                Assert.That(adapter.Snapshots.Current.DashSampleId.Value, Is.EqualTo(7UL));
                adapter.ApplySnapshots(new MotorRenderSnapshots(first, terminal, 0));
                Assert.That(adapter.Snapshots.Previous.DashId, Is.EqualTo(id));
                Assert.That(adapter.Snapshots.Current.DashId, Is.EqualTo(id));
                Assert.That((adapter.Snapshots.Previous.DashSampleId.Value,
                    adapter.Snapshots.Current.DashSampleId.Value), Is.EqualTo((7UL, 8UL)));
                var reset = new MotorSnapshot(default, default, MotorSnapshot.Motion.Grounded, default);
                adapter.ApplySnapshots(new MotorRenderSnapshots(reset, reset, 0));
                Assert.That((adapter.Snapshots.Previous.DashId.IsValid, adapter.Snapshots.Current.DashSampleId.IsValid),
                    Is.EqualTo((false, false)));
            } finally { Object.DestroyImmediate(go); }
        } }
}
