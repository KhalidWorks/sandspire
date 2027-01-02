using System;
using Sandspire.Contracts;
using Sandspire.Foundation;

namespace Sandspire.Movement.Core
{
    public sealed class DashModel : IAimStateView, IChargeView
    {
        private readonly DashConfig _config;
        private EntityId _player;
        private readonly TypedEventBus _events;
        private readonly IMeasurementProbe _probe;
        private int _sequence;
        private double _rechargeSteps;
        private (double Target, double Travelled, int Steps) _travel;
        private Vec2 _direction;
        private (SimCommand Command, Vec2 Direction, double Distance)? _buffer;
        private bool? _pendingUnlimited;

        internal RoomAttemptId Attempt => _player.Attempt;
        public bool IsAiming { get; private set; }
        public short AimX { get; private set; }
        public short AimY { get; private set; }
        public InputSampleId AppliedAimSampleId { get; private set; }
        public int Charges { get; private set; }
        public int Capacity => _config.Charges.Capacity;
        public bool IsUnlimited { get; private set; }
        public bool IsDashing => _travel.Travelled < _travel.Target;
        public Vec2 DashVelocity => IsDashing ? _direction * (float)_config.Speed : Vec2.Zero;
        public DashId AppliedDashId { get; private set; }
        public InputSampleId AppliedDashSampleId { get; private set; }

        public DashModel(DashConfig config, EntityId player, TypedEventBus events, IMeasurementProbe probe = null)
        {
            if (config.Charges.Capacity == 0) throw new ArgumentException("Configuration required.", nameof(config));
            if (!player.IsValid) throw new ArgumentException("Invalid player.", nameof(player));
            _config = config;
            _player = player;
            _events = events ?? throw new ArgumentNullException(nameof(events));
            _events.Prepare<DashStarted>();
            _probe = probe;
            Charges = config.Charges.Initial;
        }

        public void RequestUnlimited(bool enabled) => _pendingUnlimited = enabled;

        // The host calls this at an executed input boundary, in FIFO order.
        public void ApplyAimCommand(in SimCommand command) => ApplyAimCommand(command, null);

        internal void ApplyAimCommand(in SimCommand command, Vec2? direction)
        {
            switch (command.Kind)
            {
                case SimCommandKind.Walk: break;
                case SimCommandKind.AimStart:
                case SimCommandKind.AimUpdate when IsAiming:
                    SetAim(true, command);
                    break;
                case SimCommandKind.AimCancel:
                    ClearPendingInput();
                    SetAim(false, command);
                    break;
                case SimCommandKind.AimRelease when IsAiming:
                    Release(command, direction ?? new Vec2(command.AimX, command.AimY).Normalized);
                    break;
                default:
                    Reject(command);
                    break;
            }
        }

        private void SetAim(bool active, in SimCommand command)
        {
            IsAiming = active;
            (AimX, AimY) = active ? (command.AimX, command.AimY) : default((short, short));
            AppliedAimSampleId = command.SampleId;
            _probe?.MarkApplied(command.SampleId, command.Kind);
        }

        private void Release(in SimCommand command, Vec2 direction)
        {
            IsAiming = false;
            (AimX, AimY) = ((short)0, (short)0);
            AppliedAimSampleId = command.SampleId;
            if (command.AimX == 0 && command.AimY == 0)
            {
                Reject(command);
                return;
            }
            double distance = DistanceForSwipe(command.AimX, command.AimY);
            if (!IsDashing && !_buffer.HasValue)
            {
                StartDash(command, direction, distance);
                return;
            }
            if (_buffer.HasValue) _probe?.MarkReplaced(_buffer.Value.Command.SampleId, command.SampleId);
            _buffer = (command, direction, distance);
        }

        // Call before ordered input on each executed step.
        public void BeginStep()
        {
            if (_pendingUnlimited is bool enabled)
            {
                IsUnlimited = enabled;
                _pendingUnlimited = null;
            }
            if (IsDashing || !_buffer.HasValue) return;
            var buffered = _buffer.Value;
            _buffer = null;
            StartDash(buffered.Command, buffered.Direction, buffered.Distance);
        }

        private void StartDash(in SimCommand command, Vec2 direction, double distance)
        {
            if (!IsUnlimited && Charges == 0)
            {
                Reject(command);
                return;
            }
            _direction = direction;
            _travel = (distance, 0, 0);
            if (!IsUnlimited) Charges--;
            AppliedDashId = new DashId(_player.Attempt, checked(_sequence++));
            AppliedDashSampleId = command.SampleId;
            _probe?.MarkApplied(command.SampleId, command.Kind);
            _events.Enqueue(TypedEventBus.Partition.Combat, new DashStarted(AppliedDashId, _player));
        }

        internal double DistanceForSwipe(short x, short y)
        {
            double width = Math.Sqrt((double)x * x + (double)y * y) / 4096;
            double t = Math.Clamp((width - _config.SwipeFractions.Min) /
                (_config.SwipeFractions.Max - _config.SwipeFractions.Min), 0, 1);
            return _config.Distances.Min + t * (_config.Distances.Max - _config.Distances.Min);
        }

        public Vec2 TakeDashMotion(out double dashSeconds)
        {
            if (!IsDashing)
            {
                dashSeconds = 0;
                return Vec2.Zero;
            }
            double elapsed = ++_travel.Steps * FixedStepClock.StepSeconds;
            double travelled = Math.Min(_travel.Target, _config.Speed * elapsed);
            double distance = travelled - _travel.Travelled;
            _travel.Travelled = travelled;
            dashSeconds = Math.Min(FixedStepClock.StepSeconds, distance / _config.Speed);
            return _direction * (float)distance;
        }

        public void StopDash() => _travel = default;

        public void EndStep()
        {
            if (Charges == Capacity) return;
            _rechargeSteps++;
            double interval = _config.Recharge.Seconds / FixedStepClock.StepSeconds;
            if (_rechargeSteps < interval) return;
            _rechargeSteps -= interval;
            RestoreCharges(1);
        }

        public void RefundKill() => RestoreCharges(_config.Recharge.KillRefund);

        private void RestoreCharges(int amount)
        {
            Charges = Math.Min(Capacity, Charges + amount);
            if (Charges == Capacity) _rechargeSteps = 0;
        }

        public void ClearPendingInput()
        {
            if (_buffer.HasValue) Reject(_buffer.Value.Command);
            _buffer = null;
            IsAiming = false;
            (AimX, AimY) = ((short)0, (short)0);
        }

        public void ResetTraining(RoomAttemptId attempt)
        {
            var player = new EntityId(attempt, _player.Sequence);
            ClearPendingInput();
            _player = player;
            _sequence = 0;
            _rechargeSteps = 0;
            _pendingUnlimited = null;
            Charges = _config.Charges.Initial;
            StopDash();
            AppliedDashId = default;
            AppliedDashSampleId = default;
            AppliedAimSampleId = default;
        }

        private void Reject(in SimCommand command) => _probe?.MarkRejected(command.SampleId, command.Kind);
    }
}
