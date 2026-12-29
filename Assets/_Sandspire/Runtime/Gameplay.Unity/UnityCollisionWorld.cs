using System;
using Sandspire.Contracts;
using Sandspire.Foundation;
using UnityEngine;

namespace Sandspire.Gameplay.Unity
{
    public sealed class UnityCollisionWorld : ICollisionWorld
    {
        private readonly UnityCollisionBindings _bindings;
        private readonly RaycastHit[] _hits;
        private readonly Collider[] _overlaps;
        private readonly (Vec2 Start, Vec2 Delta)[] _motion;
        private readonly Quaternion _rotation;
        private readonly Quaternion _inverse;
        private readonly Vector3 _origin;
        private readonly float _supportReach;
        private bool _ready;

        public UnityCollisionWorld(UnityCollisionBindings bindings, Pose plane, float supportReach,
            (RaycastHit[] Hits, Collider[] Overlaps) scratch)
        {
            _bindings = bindings ?? throw new ArgumentNullException(nameof(bindings));
            if (!(supportReach > 0f) || !float.IsFinite(supportReach) ||
                !Mathf.Approximately(Quaternion.Dot(plane.rotation, plane.rotation), 1f) ||
                !float.IsFinite(plane.position.sqrMagnitude))
                throw new ArgumentException("Supply a finite plane with unit rotation and positive probe reach.");
            if (scratch.Hits == null || scratch.Hits.Length == 0 ||
                scratch.Overlaps == null || scratch.Overlaps.Length == 0)
                throw new ArgumentException("Supply nonempty hit and overlap scratch arrays.", nameof(scratch));
            (_rotation, _inverse, _origin) = (plane.rotation, Quaternion.Inverse(plane.rotation), plane.position);
            (_hits, _overlaps, _supportReach) = (scratch.Hits, scratch.Overlaps, supportReach);
            _motion = new (Vec2, Vec2)[bindings.Entries.Length];
        }

        /// <summary>Publish completed poses and full translations in binding order.</summary>
        /// <remarks>Keep collider geometry fixed until the next step.</remarks>
        public void BeginStep(ReadOnlySpan<Vec2> translations)
        {
            if (translations.Length != _motion.Length)
                throw new ArgumentException("Supply one full-step translation per binding.", nameof(translations));
            Physics.SyncTransforms();
            for (int i = 0; i < _motion.Length; i++)
            {
                Vector3 end = _bindings.Entries[i].Collider.transform.position;
                _motion[i] = (Project(end - _origin) - translations[i], translations[i]);
            }
            _ready = true;
        }

        public CollisionResult Sweep(in CollisionQuery query, Span<CollisionCandidate> candidates)
        {
            if (!_ready) throw new InvalidOperationException("Call BeginStep before querying collision.");
            Vec2 half = (query.BoundsMax - query.BoundsMin) * 0.5f;
            float radius = Mathf.Min(half.X, half.Y);
            if (!(radius > 0f)) throw new ArgumentException("Sweep bounds require positive extents.", nameof(query));
            // Keep the sweep sphere and support probe aligned to the same lower edge.
            Vec2 center = query.BoundsMin + new Vec2(half.X, radius), step = query.RequestedDisplacement;
            CollisionBarrier barrier = default;
            int written = 0;
            for (int i = 0; i < _motion.Length; i++)
            {
                if (!SweepBinding(i, (center, step, radius), out CollisionBarrier hit)) return Incomplete;
                if (!hit.HasHit) continue;
                if ((UnityCollisionBindings.Layer(_bindings.Entries[i].Collider) & _bindings.Barriers) != 0)
                {
                    barrier = Earlier(hit, barrier) ? hit : barrier;
                    continue;
                }
                if (written == candidates.Length) return Incomplete;
                candidates[written++] = new CollisionCandidate(hit.EntityId, _motion[i].Start,
                    _motion[i].Delta, hit.TimeOfImpact);
            }
            return ProbeSupport(center + step, radius, out SupportContact support)
                ? new CollisionResult(barrier, support, written, false)
                : Incomplete;
        }

        private bool SweepBinding(int index, (Vec2 Center, Vec2 Step, float Radius) body, out CollisionBarrier hit)
        {
            var binding = _bindings.Entries[index];
            Vec2 delta = _motion[index].Delta;
            // In the completed pose, translate the starting body by delta and sweep in relative motion.
            Vector3 start = _origin + Lift(body.Center + delta);
            Vector3 travel = Lift(body.Step - delta);
            int mask = UnityCollisionBindings.Layer(binding.Collider);
            hit = default;
            if ((mask & _bindings.Targets) != 0)
            {
                int count = _bindings.PhysicsScene.OverlapSphere(start, body.Radius, _overlaps, mask,
                    QueryTriggerInteraction.Ignore);
                if (count == _overlaps.Length) return false;
                bool overlaps = false;
                for (int i = 0; i < count; i++) overlaps |= FindBinding(_overlaps[i]) == index;
                if (overlaps)
                {
                    hit = new CollisionBarrier(binding.Id, default, default, 0f);
                    return true;
                }
            }
            return CastBinding(index, (start, travel, body.Radius), out hit);
        }

        private bool CastBinding(int index, (Vector3 Start, Vector3 Travel, float Radius) body,
            out CollisionBarrier hit)
        {
            hit = default;
            float length = body.Travel.magnitude;
            if (length == 0f) return true;
            var binding = _bindings.Entries[index];
            int count = Cast(body.Start, body.Radius, body.Travel / length, (length,
                UnityCollisionBindings.Layer(binding.Collider)));
            if (count == _hits.Length) return false;
            for (int j = 0; j < count; j++)
            {
                RaycastHit contact = _hits[j];
                if (FindBinding(contact.collider) != index) continue;
                Vector3 surface = contact.distance > 0f ? contact.point : binding.Collider.ClosestPoint(body.Start);
                Vector3 outward = contact.distance > 0f ? contact.normal : body.Start - surface;
                Vec2 normal = Project(outward.sqrMagnitude > 0f ? outward : contact.normal).Normalized;
                if (Vec2.Dot(normal, Project(body.Travel)) >= 0f) continue;
                float time = Mathf.Clamp01(contact.distance / length);
                Vec2 point = Project(surface - _origin) - _motion[index].Delta * (1f - time);
                hit = new CollisionBarrier(binding.Id, point, normal, time);
            }
            return true;
        }

        private bool ProbeSupport(Vec2 foot, float radius, out SupportContact support)
        {
            Vector3 up = _rotation * Vector3.up;
            Vector3 start = _origin + Lift(foot) + up * _supportReach;
            int count = Cast(start, radius, -up, (2f * _supportReach, _bindings.Barriers));
            support = default;
            if (count == _hits.Length) return false;
            CollisionBarrier best = default;
            for (int i = 0; i < count; i++)
            {
                RaycastHit contact = _hits[i];
                int index = FindBinding(contact.collider);
                if (index < 0) continue;
                Vec2 normal = Project(contact.normal).Normalized;
                if (contact.distance <= 0f || normal.Y <= 0f) continue;
                float time = contact.distance / (2f * _supportReach);
                var hit = new CollisionBarrier(_bindings.Entries[index].Id, default, normal, time);
                if (!Earlier(hit, best)) continue;
                best = hit;
                support = new SupportContact(hit.EntityId, normal, _motion[index].Delta);
            }
            return true;
        }

        private int FindBinding(Collider collider)
        {
            if (collider.gameObject.scene != _bindings.Scene) return -1;
            for (int i = 0; i < _motion.Length; i++)
                if (_bindings.Entries[i].Collider == collider) return i;
            throw new InvalidOperationException($"Queryable collider '{collider.name}' needs a collision binding.");
        }

        private int Cast(Vector3 start, float radius, Vector3 direction, (float Distance, int Mask) filter) =>
            _bindings.PhysicsScene.SphereCast(start, radius, direction, _hits, filter.Distance, filter.Mask,
                QueryTriggerInteraction.Ignore);

        private Vector3 Lift(Vec2 value) => _rotation * new Vector3(value.X, value.Y, 0f);
        private Vec2 Project(Vector3 value)
        {
            Vector3 local = _inverse * value;
            return new Vec2(local.x, local.y);
        }

        private static bool Earlier(CollisionBarrier hit, CollisionBarrier best) =>
            !best.HasHit || hit.TimeOfImpact < best.TimeOfImpact ||
            (hit.TimeOfImpact == best.TimeOfImpact && hit.EntityId.CompareTo(best.EntityId) < 0);

        private static CollisionResult Incomplete => new CollisionResult(default, default, 0, true);
    }
}
