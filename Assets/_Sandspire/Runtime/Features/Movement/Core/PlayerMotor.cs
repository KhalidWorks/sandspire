using System;
using Sandspire.Contracts;
using Sandspire.Foundation;
using Motion = Sandspire.Contracts.MotorSnapshot.Motion;

namespace Sandspire.Movement.Core
{
    public sealed class PlayerMotor : ISimulationStepParticipant, ITrainingResetParticipant, IMovementSettingsTarget
    {
        private readonly DashModel _dash;
        private readonly CollisionSweep _collision;
        private readonly ITrainingResetRequester _reset;
        private readonly PlayerMotorResetState _entry;
        private readonly (float Gravity, float TerminalSpeed, float Carry) _air;
        private readonly CollisionCandidate[] _noCandidates = Array.Empty<CollisionCandidate>();
        private readonly MotorMotionSegment[] _segments = new MotorMotionSegment[2];
        private (int Segments, bool Begun, bool FallRequested) _step;
        private (MotorSnapshot Previous, MotorSnapshot Current) _snapshots;
        private (Vec2 Position, Vec2 Velocity, Motion Motion, SupportContact Support) _state;
        private (WalkConfig Config, WalkIntent Intent) _walk;
        private WallAttachment _wall;

        public MotorSnapshot Current => _snapshots.Current;
        public SupportContact Support => _state.Support;
        // Views are valid until the next movement step or reset.
        public ReadOnlySpan<MotorMotionSegment> Segments => _segments.AsSpan(0, _step.Segments);
        public MotorRenderSnapshots RenderSnapshots(double fraction) =>
            new MotorRenderSnapshots(_snapshots.Previous, Current, fraction);

        public PlayerMotor(DashModel dash, ICollisionWorld world, ITrainingResetRequester reset,
            (PlayerMotorResetState Entry, float Gravity, float TerminalSpeed, float AirborneCarry,
                int CandidateCapacity) config)
            : this(dash, world, reset, (config.Entry, config.Gravity, config.TerminalSpeed,
                config.AirborneCarry, config.CandidateCapacity, (1.2, 2f))) { }

        public PlayerMotor(DashModel dash, ICollisionWorld world, ITrainingResetRequester reset,
            (PlayerMotorResetState Entry, float Gravity, float TerminalSpeed, float AirborneCarry,
                int CandidateCapacity, (double HoldSeconds, float SlideSpeed) Wall) config)
        {
            _wall = new WallAttachment(config.Wall.HoldSeconds, config.Wall.SlideSpeed);
            _dash = dash ?? throw new ArgumentNullException(nameof(dash));
            _reset = reset ?? throw new ArgumentNullException(nameof(reset));
            if (!(config.Entry.BoundsMin.X < config.Entry.BoundsMax.X) || config.CandidateCapacity < 0)
                throw new ArgumentException("Entry state and candidate capacity are required.", nameof(config));
            ValidateRate(config.Gravity, nameof(config.Gravity));
            ValidateRate(config.TerminalSpeed, nameof(config.TerminalSpeed));
            ValidateRate(config.AirborneCarry, nameof(config.AirborneCarry));
            if (config.TerminalSpeed == 0) throw new ArgumentOutOfRangeException(nameof(config.TerminalSpeed));
            _entry = config.Entry;
            _air = (config.Gravity, config.TerminalSpeed, config.AirborneCarry);
            _collision = new CollisionSweep(new MotorGeometryWorld(world, config.CandidateCapacity));
            RestoreEntry(default);
        }

        public void ApplyWalkConfig(WalkConfig config)
        {
            ValidateRate(config.SpeedUnitsPerSecond, nameof(config.SpeedUnitsPerSecond));
            ValidateRate(config.AccelerationUnitsPerSecondSquared, nameof(config.AccelerationUnitsPerSecondSquared));
            ValidateRate(config.BrakingUnitsPerSecondSquared, nameof(config.BrakingUnitsPerSecondSquared));
            _walk.Config = config;
        }

        public void ApplyWalkIntent(WalkIntent intent)
        {
            if (intent is < WalkIntent.Left or > WalkIntent.Right)
                throw new ArgumentOutOfRangeException(nameof(intent));
            _walk.Intent = intent;
        }

        public void ApplyCommand(SimCommand command)
        {
            if (command.Kind == SimCommandKind.Walk)
            {
                ApplyWalkIntent(command.Walk);
                return;
            }
            BeginStep();
            if (command.Kind is SimCommandKind.AimStart or SimCommandKind.AimCancel or SimCommandKind.AimRelease)
                _walk.Intent = WalkIntent.Neutral;
            _dash.ApplyAimCommand(command);
        }

        public void ClearPendingInput()
        {
            _walk.Intent = WalkIntent.Neutral;
            _dash.ClearPendingInput();
        }

        public void Step(double stepSeconds)
        {
            if (stepSeconds != FixedStepClock.StepSeconds)
                throw new ArgumentOutOfRangeException(nameof(stepSeconds));
            _step.Segments = 0;
            if (_step.FallRequested) return;
            BeginStep();
            var dash = (Id: default(DashId), SampleId: default(InputSampleId));
            double remaining = _dash.IsDashing ? MoveDash(stepSeconds, out dash) : stepSeconds;
            if (remaining > 0) MoveBody(remaining, !dash.Id.IsValid);
            _dash.EndStep();
            _step.Begun = false;
            _snapshots = (Current, new MotorSnapshot(_state.Position, _state.Velocity, _state.Motion, dash));
            if (_state.Position.Y < _entry.FallBelowY)
            {
                _step.FallRequested = true;
                _reset.RequestTrainingReset(ITrainingResetRequester.Reason.Fall);
            }
        }

        public void ResetTraining(RoomAttemptId attempt)
        {
            _dash.ResetTraining(attempt);
            RestoreEntry(attempt);
        }

        private void BeginStep()
        {
            if (_step.Begun) return;
            _dash.BeginStep();
            _step.Begun = true;
        }

        private double MoveDash(double stepSeconds, out (DashId Id, InputSampleId SampleId) dash)
        {
            _wall.Detach();
            Vec2 requested = _dash.TakeDashMotion(out double used);
            dash = default;
            if (!TrySweep(requested, out var result))
            {
                _dash.StopDash();
                _state.Motion = ContactMotion(_state.Support, default);
                _state.Velocity = Vec2.Zero;
                return 0;
            }
            dash = (_dash.AppliedDashId, _dash.AppliedDashSampleId);
            PublishMotion(result.Displacement, dash.Id, dash.SampleId);
            if (result.Barrier.HasHit)
            {
                _dash.StopDash();
                used *= result.Barrier.TimeOfImpact;
            }
            _state.Support = _dash.IsDashing ? default : EligibleSupport(result, default);
            _state.Motion = _dash.IsDashing ? Motion.Dashing : ContactMotion(_state.Support, result.Barrier);
            _state.Velocity = _dash.DashVelocity;
            return _dash.IsDashing ? 0 : Math.Max(0, stepSeconds - used);
        }

        private void MoveBody(double seconds, bool allowWalk)
        {
            SupportContact support = _state.Support;
            if (support.HasSupport && !TryProbeSupport(out support)) return;
            if (WallAttachment.IsWall(support) && !IsSameWall(_state.Support, support)) support = default;
            if (WallAttachment.IsWall(support))
            {
                MoveAlongWall(support, seconds);
                return;
            }
            float dt = (float)seconds;
            Vec2 velocity = support.HasSupport ? GroundVelocity(support.Normal, dt, allowWalk) : FallVelocity(dt);
            Vec2 carry = support.StepDisplacement * (dt / (float)FixedStepClock.StepSeconds);
            if (!TrySweep(velocity * dt + carry, out var result)) return;
            _wall.Detach();
            CompleteBodyMotion(result, velocity, support);
        }

        private void MoveAlongWall(SupportContact support, double seconds)
        {
            WallAttachment wall = _wall;
            Vec2 requested = wall.Advance(support, seconds, out Vec2 velocity);
            if (!TrySweep(requested, out var result)) return;
            CompleteBodyMotion(result, velocity, support);
            if (!WallAttachment.IsWall(_state.Support) || !_state.Support.EntityId.Equals(support.EntityId))
                wall.Detach();
            _wall = wall;
        }

        private void CompleteBodyMotion(CollisionSweep.Result result, Vec2 velocity, SupportContact prior)
        {
            PublishMotion(result.Displacement, default, default);
            _state.Support = EligibleSupport(result, prior);
            _state.Motion = ContactMotion(_state.Support, result.Barrier);
            if (!_state.Support.HasSupport) velocity += CarryVelocity(prior);
            if (WallAttachment.IsWall(_state.Support) && !IsSameWall(prior, _state.Support)) velocity = Vec2.Zero;
            if (result.Barrier.HasHit) velocity = RemoveInward(velocity, result.Barrier.Normal);
            if (_state.Support.HasSupport) velocity = RemoveInward(velocity, _state.Support.Normal);
            _state.Velocity = velocity;
        }

        private bool TryProbeSupport(out SupportContact support)
        {
            bool complete = TrySweep(Vec2.Zero, out var result);
            support = ReachedSupport(result);
            return complete;
        }

        private static bool IsSameWall(SupportContact left, SupportContact right) =>
            WallAttachment.IsWall(left) && left.EntityId.Equals(right.EntityId);

        private Vec2 CarryVelocity(SupportContact support) => support.Normal.Y > 0
            ? new Vec2(support.StepDisplacement.X * (_air.Carry / (float)FixedStepClock.StepSeconds), 0)
            : Vec2.Zero;

        private Vec2 FallVelocity(float seconds)
        {
            Vec2 velocity = _state.Velocity + CarryVelocity(_state.Support);
            return new Vec2(velocity.X, Math.Max(-_air.TerminalSpeed, velocity.Y - _air.Gravity * seconds));
        }

        private Vec2 GroundVelocity(Vec2 normal, float seconds, bool allowWalk)
        {
            var tangent = new Vec2(normal.Y, -normal.X);
            float current = Vec2.Dot(_state.Velocity, tangent);
            float target = allowWalk && !_dash.IsAiming ? (int)_walk.Intent * _walk.Config.SpeedUnitsPerSecond : 0;
            bool reversing = current * target < 0;
            bool braking = reversing || Math.Abs(target) < Math.Abs(current);
            float rate = braking ? _walk.Config.BrakingUnitsPerSecondSquared :
                _walk.Config.AccelerationUnitsPerSecondSquared;
            float limit = rate * seconds;
            float delta = (reversing ? 0 : target) - current;
            return tangent * (current + Math.Min(limit, Math.Max(-limit, delta)));
        }

        private bool TrySweep(Vec2 requested, out CollisionSweep.Result result)
        {
            Vec2 position = _state.Position;
            var query = new CollisionQuery(
                position, requested, position + _entry.BoundsMin, position + _entry.BoundsMax);
            return _collision.TrySweep(query, _noCandidates, Span<CollisionCandidate>.Empty, out result);
        }

        private void PublishMotion(Vec2 displacement, DashId dash, InputSampleId sample)
        {
            Vec2 start = _state.Position;
            _state.Position += displacement;
            if (start.X == _state.Position.X && start.Y == _state.Position.Y) return;
            _segments[_step.Segments++] = new MotorMotionSegment(start, _state.Position, dash, sample);
        }

        private static SupportContact ReachedSupport(CollisionSweep.Result result)
        {
            var support = GroundSupport(result.Support);
            if (support.HasSupport) return support;
            if (result.Barrier.HasHit && result.Barrier.Normal.Y > 0)
                return new SupportContact(result.Barrier.EntityId, result.Barrier.Normal, Vec2.Zero);
            return WallAttachment.IsWall(result.Support) ? result.Support : default;
        }

        private static SupportContact EligibleSupport(CollisionSweep.Result result, SupportContact prior)
        {
            var support = ReachedSupport(result);
            if (!WallAttachment.IsWall(support) || IsSameWall(prior, support)) return support;
            if (prior.HasSupport || !result.Barrier.HasHit || result.Barrier.Normal.Y != 0) return default;
            return result.Barrier.EntityId.Equals(support.EntityId) ? support : default;
        }

        private static SupportContact GroundSupport(SupportContact support) =>
            support.HasSupport && support.Normal.Y > 0 ? support : default;

        private static Motion ContactMotion(SupportContact support, CollisionBarrier barrier)
        {
            if (support.HasSupport) return support.Normal.Y > 0 ? Motion.Grounded : Motion.WallContact;
            return barrier.HasHit && barrier.Normal.X != 0 ? Motion.WallContact : Motion.Airborne;
        }

        private static Vec2 RemoveInward(Vec2 velocity, Vec2 normal) =>
            velocity - normal * Math.Min(0, Vec2.Dot(velocity, normal));

        private static void ValidateRate(float rate, string parameter)
        {
            if (!(rate >= 0 && rate < float.PositiveInfinity))
                throw new ArgumentOutOfRangeException(parameter);
        }

        private void RestoreEntry(RoomAttemptId attempt)
        {
            var support = GroundSupport(_entry.SupportFor(attempt));
            _state = (_entry.Position, _entry.Velocity, ContactMotion(support, default), support);
            var snapshot = new MotorSnapshot(_state.Position, _state.Velocity, _state.Motion, default);
            _snapshots = (snapshot, snapshot);
            _walk.Intent = WalkIntent.Neutral;
            _step = default;
            _wall.Detach();
        }
    }
}
