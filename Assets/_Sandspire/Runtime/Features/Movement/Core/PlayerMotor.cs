using System;
using Sandspire.Contracts;
using Sandspire.Foundation;
using Motion = Sandspire.Contracts.MotorSnapshot.Motion;

namespace Sandspire.Movement.Core
{
    public sealed class PlayerMotor : ISimulationStepParticipant, ITrainingResetParticipant, IMovementSettingsTarget
    {
        private readonly (DashModel Dash, AimAssist Assist) _aim;
        private DashModel _dash => _aim.Dash;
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
            : this((dash ?? throw new ArgumentNullException(nameof(dash)), null), world, reset, config) { }

        public PlayerMotor((DashModel Dash, AimAssist Assist) aim, ICollisionWorld world,
            ITrainingResetRequester reset,
            (PlayerMotorResetState Entry, float Gravity, float TerminalSpeed, float AirborneCarry,
                int CandidateCapacity, (double HoldSeconds, float SlideSpeed) Wall) config)
        {
            if (aim.Dash == null) throw new ArgumentNullException(nameof(aim));
            _aim = aim;
            _reset = reset ?? throw new ArgumentNullException(nameof(reset));
            if (!(config.Entry.BoundsMin.X < config.Entry.BoundsMax.X) || config.CandidateCapacity < 0)
                throw new ArgumentException("Entry state and candidate capacity are required.", nameof(config));
            ValidateRate(config.Gravity, nameof(config.Gravity));
            ValidateRate(config.TerminalSpeed, nameof(config.TerminalSpeed));
            ValidateRate(config.AirborneCarry, nameof(config.AirborneCarry));
            if (config.TerminalSpeed == 0) throw new ArgumentOutOfRangeException(nameof(config.TerminalSpeed));
            _wall = new WallAttachment(config.Wall.HoldSeconds, config.Wall.SlideSpeed);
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
            if (command.Kind is SimCommandKind.AimCancel or SimCommandKind.AimRelease)
                _walk.Intent = WalkIntent.Neutral;
            var assist = _aim.Assist;
            bool release = command.Kind == SimCommandKind.AimRelease && _dash.IsAiming;
            Vec2? direction = release ? assist?.ResolveRelease(_dash, _state.Position, _entry, command) : null;
            _dash.ApplyAimCommand(command, direction);
            if (release || command.Kind is SimCommandKind.AimStart or SimCommandKind.AimCancel)
                assist?.Hide(_dash.AppliedAimSampleId);
        }

        public void ClearPendingInput()
        {
            _walk.Intent = WalkIntent.Neutral;
            _dash.ClearPendingInput();
            _aim.Assist?.Hide(_dash.AppliedAimSampleId);
        }

        public void Step(double stepSeconds)
        {
            if (stepSeconds != FixedStepClock.StepSeconds)
                throw new ArgumentOutOfRangeException(nameof(stepSeconds));
            _step.Segments = 0;
            if (_step.FallRequested) return;
            BeginStep();
            _aim.Assist?.Publish(_dash, _state.Position, _entry);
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
            _aim.Assist?.Hide(default);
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
            _state.Support = GroundSupport(_state.Support);
            Vec2 requested = _dash.TakeDashMotion(out double used);
            dash = default;
            if (!TrySweep(requested, out var result))
            {
                _dash.StopDash();
                _state.Motion = ContactMotion(_state.Support);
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
            _state.Support = _dash.IsDashing ? default : ReachedSupport(result, requested);
            _state.Motion = _dash.IsDashing ? Motion.Dashing : ContactMotion(_state.Support);
            _state.Velocity = _dash.DashVelocity;
            return _dash.IsDashing ? 0 : Math.Max(0, stepSeconds - used);
        }

        private void MoveBody(double elapsed, bool allowWalk)
        {
            SupportContact support = _state.Support;
            if (support.HasSupport && !TryProbeSupport(out support)) return;
            if (WallAttachment.IsWall(support))
            {
                MoveAlongWall(support, elapsed);
                return;
            }

            ClearLostWall(support);
            float seconds = (float)elapsed;
            Vec2 velocity = support.HasSupport
                ? GroundVelocity(support.Normal, seconds, allowWalk)
                : FallVelocity(seconds);
            Vec2 carry = support.StepDisplacement * (seconds / (float)FixedStepClock.StepSeconds);
            Vec2 requested = velocity * seconds + carry;
            if (!TrySweep(requested, out var result)) return;
            _state.Support = ReachedSupport(result, support.HasSupport ? Vec2.Zero : requested);
            if (!WallAttachment.IsWall(_state.Support))
            {
                CompleteBodyMotion(result, DepartureVelocity(velocity, support));
                return;
            }

            CompleteBodyMotion(result, Vec2.Zero);
            double remaining = elapsed * (1 - (double)result.Barrier.TimeOfImpact);
            if (remaining > 0 && _step.Segments < _segments.Length) MoveAlongWall(_state.Support, remaining);
        }

        private bool TryProbeSupport(out SupportContact support)
        {
            bool complete = TrySweep(Vec2.Zero, out var result);
            support = GroundSupport(result.Support);
            if (!support.HasSupport && WallAttachment.Matches(_state.Support, result.Support))
                support = result.Support;
            return complete;
        }

        private void ClearLostWall(SupportContact support)
        {
            if (!WallAttachment.IsWall(_state.Support)) return;
            if (!support.HasSupport) _state.Velocity += CarryVelocity(_state.Support);
            _wall.Detach();
            _state.Support = default;
            _state.Motion = Motion.Airborne;
        }

        private void MoveAlongWall(SupportContact support, double seconds)
        {
            // Commit the timer only once the sweep and its endpoint query are complete.
            var wall = _wall;
            Vec2 requested = wall.Advance(support, seconds, out Vec2 velocity);
            if (!TrySweep(requested, out var result)) return;

            _state.Support = ReachedSupport(result, requested, support);
            if (!WallAttachment.Matches(support, _state.Support)) wall.Detach();
            _wall = wall;
            CompleteBodyMotion(result, DepartureVelocity(velocity, support));
        }

        private void CompleteBodyMotion(CollisionSweep.Result result, Vec2 velocity)
        {
            PublishMotion(result.Displacement, default, default);
            _state.Motion = ContactMotion(_state.Support);
            if (result.Barrier.HasHit) velocity = RemoveInward(velocity, result.Barrier.Normal);
            _state.Velocity = _state.Support.HasSupport ? RemoveInward(velocity, _state.Support.Normal) : velocity;
        }

        private Vec2 DepartureVelocity(Vec2 velocity, SupportContact support)
        {
            if (_state.Support.HasSupport) return velocity;
            return velocity + CarryVelocity(support);
        }

        private Vec2 CarryVelocity(SupportContact support) =>
            new Vec2(support.StepDisplacement.X * (_air.Carry / (float)FixedStepClock.StepSeconds), 0);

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

        private static SupportContact ReachedSupport(CollisionSweep.Result result, Vec2 requested,
            SupportContact attached = default)
        {
            var ground = ReachedSupport(result);
            return ground.HasSupport ? ground : WallAttachment.Resolve(result, requested, attached);
        }

        private static SupportContact ReachedSupport(CollisionSweep.Result result)
        {
            var support = GroundSupport(result.Support);
            if (support.HasSupport || !result.Barrier.HasHit || result.Barrier.Normal.Y <= 0) return support;
            return new SupportContact(result.Barrier.EntityId, result.Barrier.Normal, Vec2.Zero);
        }

        private static SupportContact GroundSupport(SupportContact support) =>
            support.HasSupport && support.Normal.Y > 0 ? support : default;

        private static Motion ContactMotion(SupportContact support)
        {
            if (WallAttachment.IsWall(support)) return Motion.WallContact;
            return support.HasSupport ? Motion.Grounded : Motion.Airborne;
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
            _wall.Detach();
            var support = GroundSupport(_entry.SupportFor(attempt));
            _state = (_entry.Position, _entry.Velocity, ContactMotion(support), support);
            var snapshot = new MotorSnapshot(_state.Position, _state.Velocity, _state.Motion, default);
            _snapshots = (snapshot, snapshot);
            _walk.Intent = WalkIntent.Neutral;
            _step = default;
        }
    }
}
