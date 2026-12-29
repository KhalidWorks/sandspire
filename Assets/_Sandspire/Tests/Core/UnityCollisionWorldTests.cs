using System;
using System.Collections.Generic;
using NUnit.Framework;
using Sandspire.Contracts;
using Sandspire.Foundation;
using Sandspire.Gameplay.Unity;
using Sandspire.Movement.Core;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using EntityId = Sandspire.Foundation.EntityId;
namespace Sandspire.Tests.Core
{
    public sealed class UnityCollisionWorldTests
    {
        private const int BarrierLayer = 0;
        private const int TargetLayer = 2;
        private readonly List<UnityCollisionBindings.Binding> _entries = new();
        private readonly RoomAttemptId _attempt = new(new RoomInstanceId(new RunId("collision"), 1), "attempt");
        private Scene _scene;
        [SetUp]
        public void OpenScene() => _scene = EditorSceneManager.NewPreviewScene();
        [TearDown]
        public void CloseScene()
        {
            _entries.Clear();
            if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene);
        }
        [Test]
        public void Sweep_RejectsInvalidSceneBindings()
        {
            Add(BarrierLayer, 1, Vector3.right, Vector3.one);
            Assert.Throws<ArgumentNullException>(() => new UnityCollisionBindings(_scene, 1, 4, null));
            Assert.Throws<ArgumentException>(() => new UnityCollisionBindings(_scene, 1, 1, _entries.ToArray()));
            Assert.Throws<ArgumentException>(() => new UnityCollisionBindings(default, 1, 4, _entries.ToArray()));
            Assert.Throws<ArgumentException>(() =>
                new UnityCollisionBindings(_scene, 1, 4, new UnityCollisionBindings.Binding[1]));
            Add(TargetLayer, 2, Vector3.left, Vector3.one);
            _entries.RemoveAt(1);
            Assert.That(Assert.Throws<ArgumentException>(() => MakeWorld()).Message, Does.Contain("Collider 2"));
        }
        [TestCase(false), TestCase(true)]
        public void Sweep_ClipsAtFirstBarrier(bool corner)
        {
            Add(BarrierLayer, 5, new Vector3(2.05f, 0f), new Vector3(0.1f, corner ? 8f : 0.2f, 3f));
            if (corner) Add(BarrierLayer, 1, new Vector3(0f, 2.05f), new Vector3(8f, 0.1f, 3f));
            Add(TargetLayer, 2, new Vector3(3f, corner ? 3f : 0f), Vector3.one * 0.2f);
            Add(TargetLayer, 4, new Vector3(1f, corner ? 1f : 0f), Vector3.one * 0.2f);
            Add(TargetLayer, 3, new Vector3(0.5f, corner ? 0.5f : 0f), Vector3.one * 0.2f);
            var solver = new CollisionSweep(MakeWorld());
            var contacts = new CollisionCandidate[3];
            var query = Query(0f, 0f, new Vec2(4f, corner ? 4f : 0f), corner ? 0f : 1f);
            Assert.That(solver.TrySweep(query, contacts, new CollisionCandidate[3], out var result), Is.True);
            Assert.That(result.Displacement.X, Is.EqualTo(1.75f).Within(0.001f));
            Assert.That(result.Barrier.EntityId.Sequence, Is.EqualTo(corner ? 1 : 5));
            Assert.That(result.Barrier.Normal.Length, Is.EqualTo(1f).Within(0.001f));
            Assert.That(result.CandidateCount, Is.EqualTo(2));
            Assert.That(contacts[0].EntityId.Sequence, Is.EqualTo(3));
            Assert.That(contacts[1].EntityId.Sequence, Is.EqualTo(4));
        }
        [Test]
        public void Sweep_ReportsCrossingTarget()
        {
            Add(BarrierLayer, 1, Vector3.down * 10f, Vector3.one);
            Add(TargetLayer, 2, new Vector3(2f, 2f), Vector3.one * 0.2f);
            var world = MakeWorld();
            world.BeginStep(new[] { Vec2.Zero, new Vec2(0f, 4f) });
            var contacts = new CollisionCandidate[1];
            var result = world.Sweep(Query(0f, 0f, new Vec2(4f, 0f)), contacts);
            Assert.That(result.InsufficientCandidateCapacity, Is.False);
            Assert.That(result.CandidatesWritten, Is.EqualTo(1));
            Assert.That(contacts[0].EntityId.Sequence, Is.EqualTo(2));
            Assert.That(contacts[0].StartPosition, Is.EqualTo(new Vec2(2f, -2f)));
            Assert.That(contacts[0].StepDisplacement, Is.EqualTo(new Vec2(0f, 4f)));
            Assert.That(contacts[0].TimeOfImpact, Is.EqualTo((1.9f - 0.25f / Mathf.Sqrt(2f)) / 4f).Within(0.002f));
        }
        [Test]
        public void Sweep_ReportsCurrentStepSupport()
        {
            var platform = Add(BarrierLayer, 1, Vector3.down * 0.1f, new Vector3(1f, 0.2f, 2f));
            platform.transform.rotation = Quaternion.Euler(0f, 0f, 12f);
            Add(BarrierLayer, 2, new Vector3(0.6f, 0.5f), new Vector3(0.1f, 2f, 2f));
            var world = MakeWorld();
            var sweep = new CollisionSweep(world);
            foreach (float dx in new[] { 0.04f, -0.02f, 0f })
            {
                platform.transform.position += Vector3.right * dx;
                world.BeginStep(new[] { new Vec2(dx, 0f), Vec2.Zero });
                var query = Query(0f, 0.38f, new Vec2(1f, 0f));
                Assert.That(sweep.TrySweep(query, Array.Empty<CollisionCandidate>(), default, out var result), Is.True);
                Assert.That(result.Barrier.EntityId.Sequence, Is.EqualTo(2));
                Assert.That(result.Support.EntityId, Is.EqualTo(_entries[0].Id));
                Assert.That(result.Support.Normal.Y, Is.EqualTo(Mathf.Cos(12f * Mathf.Deg2Rad)).Within(0.002f));
                Assert.That(result.Support.StepDisplacement, Is.EqualTo(new Vec2(dx, 0f)));
                var endpoint = Query(result.Displacement.X, 0.38f, Vec2.Zero);
                Assert.That(world.Sweep(endpoint, default).Support, Is.EqualTo(result.Support));
            }
            Assert.That(world.Sweep(Query(-1f, 0.4f, Vec2.Zero), default).Support.HasSupport, Is.False);
        }
        [Test]
        public void Sweep_DistinguishesOverflowFromMiss()
        {
            Add(BarrierLayer, 1, new Vector3(3f, 0f), Vector3.one);
            Add(TargetLayer, 2, new Vector3(1f, 0f), Vector3.one * 0.2f);
            var sweep = Query(0f, 0f, new Vec2(4f, 0f));
            var buffer = new CollisionCandidate[1];
            var tight = MakeWorld(1);
            Assert.That(tight.Sweep(sweep, buffer).InsufficientCandidateCapacity, Is.True);
            Assert.That(tight.Sweep(Query(1f, 0f, Vec2.Zero), buffer).InsufficientCandidateCapacity, Is.True);
            var world = MakeWorld();
            Assert.That(world.Sweep(sweep, default).InsufficientCandidateCapacity, Is.True);
            Assert.That(world.Sweep(sweep, buffer).CandidatesWritten, Is.EqualTo(1));
            var miss = world.Sweep(Query(0f, 5f, new Vec2(4f, 0f)), buffer);
            Assert.That(miss.InsufficientCandidateCapacity, Is.False);
            Assert.That(miss.CandidatesWritten, Is.Zero);
            Assert.That(miss.Barrier.HasHit, Is.False);
            Assert.That(miss.Support.HasSupport, Is.False);
        }
        [Test]
        public void Sweep_IgnoresSupportFromAnotherScene()
        {
            Scene other = EditorSceneManager.NewPreviewScene();
            try
            {
                Assert.That(other.GetPhysicsScene(), Is.EqualTo(_scene.GetPhysicsScene()));
                var floor = Add(BarrierLayer, 1, Vector3.down * 0.5f, Vector3.one);
                SceneManager.MoveGameObjectToScene(floor.gameObject, other);
                _entries.Clear();
                Add(BarrierLayer, 2, Vector3.right * 5f, Vector3.one);
                var query = Query(0f, 0.35f, Vec2.Zero);
                var result = MakeWorld().Sweep(query, default);
                Assert.That(result.InsufficientCandidateCapacity, Is.False);
                Assert.That(result.Support.HasSupport, Is.False);
                Assert.That(MakeWorld(1).Sweep(query, default).InsufficientCandidateCapacity, Is.True);
            }
            finally { EditorSceneManager.ClosePreviewScene(other); }
        }
        private UnityCollisionWorld MakeWorld(int hitCapacity = 8)
        {
            var bindings = new UnityCollisionBindings(_scene, 1 << BarrierLayer, 1 << TargetLayer, _entries.ToArray());
            var world = new UnityCollisionWorld(bindings, Pose.identity, 0.2f,
                (new RaycastHit[hitCapacity], new Collider[hitCapacity]));
            world.BeginStep(new Vec2[_entries.Count]);
            return world;
        }
        private BoxCollider Add(int layer, int id, Vector3 position, Vector3 size)
        {
            var obj = new GameObject($"Collider {id}") { layer = layer };
            SceneManager.MoveGameObjectToScene(obj, _scene);
            obj.transform.position = position;
            var collider = obj.AddComponent<BoxCollider>();
            collider.size = size;
            _entries.Add(new UnityCollisionBindings.Binding(collider, new EntityId(_attempt, id)));
            return collider;
        }
        private static CollisionQuery Query(float x, float y, Vec2 step, float extraHeight = 0f)
        {
            var center = new Vec2(x, y);
            var half = new Vec2(0.25f, 0.25f);
            return new CollisionQuery(center, step, center - half, center + half + new Vec2(0f, extraHeight));
        }
    }
}
