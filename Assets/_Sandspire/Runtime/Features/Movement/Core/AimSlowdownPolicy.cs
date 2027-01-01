using System;
using Sandspire.Contracts;
using Sandspire.Foundation;

namespace Sandspire.Movement.Core
{
    public sealed class AimSlowdownPolicy : IAimTimePolicy, IAimSlowdownSettingsTarget, ITrainingResetParticipant
    {
        private readonly IAimStateView _aim;
        private readonly double _capacity;
        private readonly double _refillPerSecond;
        private double _remaining;
        private double _timeScale;

        public AimSlowdownPolicy(IAimStateView aim, double timeScale,
            double capacitySeconds, (double AmountSeconds, double IntervalSeconds) refill)
        {
            _aim = aim ?? throw new ArgumentNullException(nameof(aim));
            ValidateSeconds(capacitySeconds, nameof(capacitySeconds));
            ValidateSeconds(refill.AmountSeconds, nameof(refill));
            ValidateSeconds(refill.IntervalSeconds, nameof(refill));
            if (refill.IntervalSeconds == 0 || double.IsInfinity(refill.AmountSeconds / refill.IntervalSeconds))
                throw new ArgumentOutOfRangeException(nameof(refill));
            _capacity = _remaining = capacitySeconds;
            _refillPerSecond = refill.AmountSeconds / refill.IntervalSeconds;
            ApplyAimTimeScale(timeScale);
        }

        public void ApplyAimTimeScale(double timeScale)
        {
            if (!(timeScale > 0 && timeScale <= 1))
                throw new ArgumentOutOfRangeException(nameof(timeScale));
            _timeScale = timeScale;
        }

        public double ConvertAdmittedSeconds(double admittedElapsedSeconds)
        {
            ValidateSeconds(admittedElapsedSeconds, nameof(admittedElapsedSeconds));
            if (!_aim.IsAiming)
            {
                _remaining = Math.Min(_capacity, _remaining + admittedElapsedSeconds * _refillPerSecond);
                return admittedElapsedSeconds;
            }
            double slowed = Math.Min(_remaining, admittedElapsedSeconds);
            _remaining -= slowed;
            return admittedElapsedSeconds - slowed * (1 - _timeScale);
        }

        public void ResetTraining(RoomAttemptId attempt) => _remaining = _capacity;

        private static void ValidateSeconds(double seconds, string name)
        {
            if (!(seconds >= 0 && seconds < double.PositiveInfinity))
                throw new ArgumentOutOfRangeException(name);
        }
    }
}
