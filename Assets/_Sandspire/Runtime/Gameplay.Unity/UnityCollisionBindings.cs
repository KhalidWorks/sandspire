using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using EntityId = Sandspire.Foundation.EntityId;

namespace Sandspire.Gameplay.Unity
{
    public sealed class UnityCollisionBindings
    {
        public readonly struct Binding
        {
            public Collider Collider { get; }
            public EntityId Id { get; }
            public Binding(Collider collider, EntityId id) => (Collider, Id) = (collider, id);
        }

        internal readonly Binding[] Entries;
        internal readonly PhysicsScene PhysicsScene;
        internal readonly Scene Scene;
        internal readonly int Barriers;
        internal readonly int Targets;

        public UnityCollisionBindings(Scene scene, LayerMask barriers, LayerMask targets, Binding[] entries)
        {
            if (!scene.IsValid() || !scene.isLoaded)
                throw new ArgumentException("Supply a loaded collision scene.", nameof(scene));
            Scene = scene;
            PhysicsScene = scene.GetPhysicsScene();
            if (!PhysicsScene.IsValid())
                throw new ArgumentException("The collision scene needs a valid 3D physics context.", nameof(scene));
            if ((barriers.value & targets.value) != 0 || barriers.value == 0)
                throw new ArgumentException("Supply a barrier mask disjoint from the target mask.");
            Barriers = barriers.value;
            Targets = targets.value;
            Entries = (Binding[])(entries ?? throw new ArgumentNullException(nameof(entries))).Clone();
            Physics.SyncTransforms();
            ValidateEntries(scene);
            ValidateGeometry(scene);
        }
        internal static int Layer(Collider collider) => 1 << collider.gameObject.layer;

        private bool Eligible(Collider collider) =>
            collider.enabled && collider.gameObject.activeInHierarchy && !collider.isTrigger &&
            (Layer(collider) & (Barriers | Targets)) != 0;

        private void ValidateEntries(Scene scene)
        {
            for (int i = 0; i < Entries.Length; i++)
            {
                Binding entry = Entries[i];
                Collider collider = entry.Collider;
                if (!collider || !entry.Id.IsValid)
                    throw new ArgumentException($"Binding {i} needs a collider and a valid attempt ID.");
                if (collider.gameObject.scene != scene || !Eligible(collider) || collider.bounds.size == Vector3.zero)
                    throw new ArgumentException(
                        $"Binding {i} ({collider.name}) needs active geometry in the scene and collision masks.");
                for (int j = 0; j < i; j++)
                    if (Entries[j].Collider == collider || Entries[j].Id.Equals(entry.Id))
                        throw new ArgumentException($"Binding {i} ({collider.name}) repeats a collider or ID.");
            }
        }

        private void ValidateGeometry(Scene scene)
        {
            bool hasBarrier = false;
            foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Collider collider in root.GetComponentsInChildren<Collider>())
            {
                if (!Eligible(collider)) continue;
                if (Array.FindIndex(Entries, entry => entry.Collider == collider) < 0)
                    throw new ArgumentException($"Queryable collider '{collider.name}' needs a collision binding.");
                hasBarrier |= (Layer(collider) & Barriers) != 0;
            }
            if (!hasBarrier)
                throw new ArgumentException("The scene needs at least one bound barrier collider.");
        }
    }
}
