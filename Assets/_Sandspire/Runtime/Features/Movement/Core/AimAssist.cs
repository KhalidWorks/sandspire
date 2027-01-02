using System;
using Sandspire.Contracts;
using Sandspire.Foundation;
using AimTarget = Sandspire.Contracts.IAimTargetSnapshot.AimTarget;

namespace Sandspire.Movement.Core
{
    public sealed class AimAssist : IAimPreviewView
    {
        private readonly IAimTargetSnapshot _targets;
        private readonly IFrozenAimGeometry _geometry;
        private readonly AimTarget[] _scratch;
        private readonly double _halfAngle, _rangeSquared;
        private readonly int _dwellSteps;
        private EntityId _published;
        private int _age;

        public AimPreviewSnapshot Preview { get; private set; }

        public AimAssist(IAimTargetSnapshot targets, IFrozenAimGeometry geometry,
            (double HalfAngleDegrees, double Range, int DwellSteps) settings)
        {
            _targets = targets ?? throw new ArgumentNullException(nameof(targets));
            _geometry = geometry ?? throw new ArgumentNullException(nameof(geometry));
            if (!(settings.HalfAngleDegrees >= 0 && settings.HalfAngleDegrees <= 180) ||
                !(settings.Range >= 0 && settings.Range <= 100) || settings.DwellSteps <= 0)
                throw new ArgumentOutOfRangeException(nameof(settings.DwellSteps), "Invalid aim assist settings.");
            _scratch = new AimTarget[targets.Capacity];
            _halfAngle = settings.HalfAngleDegrees * (Math.PI / 180);
            _rangeSquared = settings.Range * settings.Range;
            _dwellSteps = settings.DwellSteps;
        }

        internal void Publish(DashModel dash, Vec2 origin, PlayerMotorResetState body)
        {
            var raw = new Vec2(dash.AimX, dash.AimY);
            if (!dash.IsAiming || raw.LengthSquared == 0)
            {
                HideIfChanged(dash.AppliedAimSampleId);
                return;
            }

            var pose = (dash.Attempt, origin);
            var (id, direction) = Select(dash.Attempt, origin, raw, default);
            float distance = (float)dash.DistanceForSwipe(dash.AimX, dash.AimY);
            if (!TryPredict(pose, body, direction * distance, out var prediction))
            {
                Hide(dash.AppliedAimSampleId);
                return;
            }

            _age = !id.IsValid ? 0 : id.Equals(_published) ? Math.Min(_age, _dwellSteps - 1) + 1 : 1;
            _published = id;
            Preview = new AimPreviewSnapshot(true, (origin, prediction.Arrival, prediction.Arrival),
                prediction.Barrier, dash.AppliedAimSampleId);
        }

        internal Vec2 ResolveRelease(DashModel dash, Vec2 origin, PlayerMotorResetState body, in SimCommand command)
        {
            var raw = new Vec2(command.AimX, command.AimY);
            if (_age < _dwellSteps || raw.LengthSquared == 0 || !_published.IsValid)
                return raw.Normalized;

            var (id, resolved) = Select(dash.Attempt, origin, raw, _published);
            float distance = (float)dash.DistanceForSwipe(command.AimX, command.AimY);
            if (id.IsValid && !TryPredict((dash.Attempt, origin), body, resolved * distance, out _))
                return raw.Normalized;
            return resolved;
        }

        private void HideIfChanged(InputSampleId sample)
        {
            if (Preview.IsVisible || !Preview.AppliedAimSampleId.Equals(sample)) Hide(sample);
        }

        internal void Hide(InputSampleId sample)
        {
            _published = default;
            _age = 0;
            Preview = new AimPreviewSnapshot(false, default, default, sample);
        }

        private (EntityId Id, Vec2 Direction) Select(RoomAttemptId attempt, Vec2 origin, Vec2 raw, EntityId required)
        {
            var fallback = (default(EntityId), raw.Normalized);
            if (!TryReadTargets(attempt, out int count)) return fallback;

            EntityId best = default;
            Vec2 bestOffset = default;
            double bestSquared = _rangeSquared;
            for (int i = 0; i < count; i++)
            {
                AimTarget candidate = _scratch[i];
                Vec2 offset = candidate.Position - origin;
                double squared = (double)offset.X * offset.X + (double)offset.Y * offset.Y;
                if (!Matches(candidate.Id, attempt, required) || !InRange(squared) || !WithinCone(raw, offset))
                    continue;

                if (!_geometry.TryTraceFrozen(attempt, origin, candidate.Position, out var wall)) return fallback;
                if (wall.HasHit || !RanksFirst(candidate.Id, squared, best, bestSquared)) continue;
                (best, bestOffset, bestSquared) = (candidate.Id, offset, squared);
            }

            return best.IsValid ? (best, bestOffset.Normalized) : fallback;
        }

        private bool TryReadTargets(RoomAttemptId attempt, out int count)
        {
            count = 0;
            return _targets.TryCopy(attempt, _scratch, out count) &&
                count >= 0 && count <= _scratch.Length;
        }

        private static bool Matches(EntityId id, RoomAttemptId attempt, EntityId required) =>
            id.IsValid && id.Attempt.Equals(attempt) && (!required.IsValid || id.Equals(required));

        private bool InRange(double squared) => squared > 0 && squared <= _rangeSquared;

        private static bool RanksFirst(EntityId id, double squared, EntityId best, double bestSquared) =>
            !best.IsValid || squared < bestSquared || (squared == bestSquared && id.CompareTo(best) < 0);

        private bool WithinCone(Vec2 raw, Vec2 offset)
        {
            double dot = (double)raw.X * offset.X + (double)raw.Y * offset.Y;
            double cross = (double)raw.X * offset.Y - (double)raw.Y * offset.X;
            return Math.Atan2(Math.Abs(cross), dot) <= _halfAngle;
        }

        private bool TryPredict((RoomAttemptId Attempt, Vec2 Origin) pose, PlayerMotorResetState body,
            Vec2 displacement, out (CollisionBarrier Barrier, Vec2 Arrival) prediction)
        {
            Vec2 origin = pose.Origin;
            var query = new CollisionQuery(origin, displacement, origin + body.BoundsMin, origin + body.BoundsMax);
            prediction = default;
            if (!_geometry.TrySweepFrozen(pose.Attempt, query, out var barrier)) return false;
            float limit = barrier.HasHit ? barrier.TimeOfImpact : 1f;
            if (!(limit >= 0f && limit <= 1f)) return false;
            prediction = (barrier, origin + displacement * limit);
            return true;
        }
    }
}
