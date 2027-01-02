using NUnit.Framework;
using Sandspire.Contracts;
using Sandspire.Foundation;
using Sandspire.Gameplay.Unity;
using UnityEngine;
namespace Sandspire.Tests.Core
{
    public sealed class HeroMotorAdapterTests
    {
        [Test]
        public void ApplySnapshots_ZeroStepPreservesCompletedPair()
        {
            var go = new GameObject("Hero");
            try {
                var adapter = go.AddComponent<HeroMotorAdapter>();
                var plane = new Pose(new Vector3(10, 20, 30), Quaternion.Euler(0, 0, 90));
                adapter.Initialize(go.transform, go.AddComponent<BoxCollider>(), plane);
                var id = new DashId(new RoomAttemptId(new RoomInstanceId(new RunId("run"), 1), "entry"), 1);
                var previous = new MotorSnapshot(new Vec2(1, 2), default, MotorSnapshot.Motion.Dashing,
                    (id, new InputSampleId(7)));
                var current = new MotorSnapshot(new Vec2(3, 4), default, MotorSnapshot.Motion.Airborne, default);
                adapter.ApplySnapshots(new MotorRenderSnapshots(previous, current, 0.25));
                adapter.ApplySnapshots(new MotorRenderSnapshots(previous, current, 0.75));
                Assert.That(adapter.Snapshots.Previous.DashId, Is.EqualTo(id));
                Assert.That(adapter.Snapshots.Previous.DashSampleId.Value, Is.EqualTo(7UL));
                Assert.That(adapter.Snapshots.Current.Position, Is.EqualTo(current.Position));
                Assert.That(adapter.Snapshots.InterpolationFraction, Is.EqualTo(0.75));
                Assert.That(Vector3.Distance(go.transform.position, plane.position + plane.rotation *
                    new Vector3(3, 4, 0)), Is.LessThan(0.0001f));
                adapter.ApplySnapshots(new MotorRenderSnapshots(current, current, 0));
                Assert.That(adapter.Snapshots.Previous.DashId.IsValid, Is.False);
                Assert.That(adapter.Snapshots.Previous.DashSampleId.IsValid, Is.False);
            } finally { Object.DestroyImmediate(go); }
        }
        [Test]
        public void ReadCollisionBounds_ReturnsStableMotorRelativeOffsets()
        {
            var go = new GameObject("Hero");
            try {
                var adapter = go.AddComponent<HeroMotorAdapter>();
                var body = go.AddComponent<BoxCollider>();
                body.center = new Vector3(1, 2, 0); body.size = new Vector3(2, 4, 1);
                adapter.Initialize(go.transform, body, Pose.identity);
                var bounds = adapter.ReadCollisionBounds();
                Assert.That(bounds.Min, Is.EqualTo(new Vec2(0, 0)));
                Assert.That(bounds.Max, Is.EqualTo(new Vec2(2, 4)));
                var moved = new MotorSnapshot(new Vec2(5, 6), default, MotorSnapshot.Motion.Grounded, default);
                adapter.ApplySnapshots(new MotorRenderSnapshots(moved, moved, 0));
                Assert.That(adapter.ReadCollisionBounds(), Is.EqualTo(bounds));
            } finally { Object.DestroyImmediate(go); }
        }
    }
}
