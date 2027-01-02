using System;
using Sandspire.Contracts;
using Sandspire.Foundation;
using UnityEngine;

namespace Sandspire.Gameplay.Unity
{
    public sealed class HeroMotorAdapter : MonoBehaviour
    {
        private Transform _root;
        private Pose _plane;
        private (Vec2 Min, Vec2 Max) _bounds;
        private bool _initialized;

        public MotorRenderSnapshots Snapshots { get; private set; }

        public void Initialize(Transform root, BoxCollider body, Pose plane)
        {
            if (!root) throw new ArgumentNullException(nameof(root));
            if (!body) throw new ArgumentNullException(nameof(body));
            if (!float.IsFinite(plane.position.sqrMagnitude) ||
                !Mathf.Approximately(Quaternion.Dot(plane.rotation, plane.rotation), 1f))
                throw new ArgumentException("Supply a finite plane with unit rotation.", nameof(plane));
            _bounds = CalculateBounds(root, body, plane);
            (_root, _plane, _initialized) = (root, plane, true);
        }

        public (Vec2 Min, Vec2 Max) ReadCollisionBounds()
        {
            EnsureInitialized();
            return _bounds;
        }

        public void ApplySnapshots(MotorRenderSnapshots snapshots)
        {
            EnsureInitialized();
            Snapshots = snapshots;
            Vec2 position = snapshots.Current.Position;
            _root.position = _plane.position + _plane.rotation * new Vector3(position.X, position.Y, 0f);
        }

        private static (Vec2 Min, Vec2 Max) CalculateBounds(Transform root, BoxCollider body, Pose plane)
        {
            Vector3 half = body.size * 0.5f;
            Quaternion inverse = Quaternion.Inverse(plane.rotation);
            Vector3 origin = root.position;
            float minX = float.PositiveInfinity, minY = float.PositiveInfinity;
            float maxX = float.NegativeInfinity, maxY = float.NegativeInfinity;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = body.center + new Vector3(
                    (i & 1) == 0 ? -half.x : half.x, (i & 2) == 0 ? -half.y : half.y,
                    (i & 4) == 0 ? -half.z : half.z);
                Vector3 offset = inverse * (body.transform.TransformPoint(corner) - origin);
                minX = Mathf.Min(minX, offset.x);
                minY = Mathf.Min(minY, offset.y);
                maxX = Mathf.Max(maxX, offset.x);
                maxY = Mathf.Max(maxY, offset.y);
            }
            ValidateBounds(minX, minY, maxX, maxY);
            return (new Vec2(minX, minY), new Vec2(maxX, maxY));
        }

        private static void ValidateBounds(float minX, float minY, float maxX, float maxY)
        {
            if (!float.IsFinite(minX) || !float.IsFinite(minY) || !float.IsFinite(maxX) || !float.IsFinite(maxY) ||
                !(minX < maxX) || !(minY < maxY))
                throw new ArgumentException("Body bounds must be finite and have positive extent.");
        }

        private void EnsureInitialized()
        {
            if (!_initialized) throw new InvalidOperationException("Initialize the hero adapter first.");
        }
    }
}
