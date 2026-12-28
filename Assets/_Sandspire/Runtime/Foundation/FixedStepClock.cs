using System;

namespace Sandspire.Foundation
{
    public sealed class FixedStepClock
    {
        public const double StepSeconds = 1.0 / 120.0;
        private const double AdmissionLimitSeconds = 0.05;
        private const int DefaultStepCap = 6;

        private static readonly double LargestFractionSeconds =
            BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(StepSeconds) - 1);

        private readonly ISimulationLog _log;
        private readonly int _stepCap;
        private readonly Func<double, double> _convertAdmittedSeconds;
        private int _pendingSteps;
        private double _remainderSeconds;
        private double _remainingHitStopSeconds;

        // Prepare the optional policy before advancing. It must run synchronously and deterministically,
        // without allocating or calling back into the clock. Return finite seconds in [0, admitted].
        public FixedStepClock(
            ISimulationLog log, int stepCap = DefaultStepCap, Func<double, double> convertAdmittedSeconds = null)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
            if (stepCap < 1 || stepCap > DefaultStepCap)
                throw new ArgumentOutOfRangeException(nameof(stepCap));

            _stepCap = stepCap;
            _convertAdmittedSeconds = convertAdmittedSeconds;
        }

        public double InterpolationFraction => _remainderSeconds / StepSeconds;

        public void Reset()
        {
            _pendingSteps = 0;
            _remainderSeconds = 0;
            _remainingHitStopSeconds = 0;
        }

        public void RequestHitStop(double durationSeconds)
        {
            ValidateDuration(durationSeconds, nameof(durationSeconds));
            _remainingHitStopSeconds = Math.Max(_remainingHitStopSeconds, durationSeconds);
        }

        // Returns the number of fixed steps the host should execute for this frame.
        public int Advance(double elapsedSeconds) => Advance(elapsedSeconds, isPaused: false);

        public int Advance(double elapsedSeconds, bool isPaused)
        {
            ValidateDuration(elapsedSeconds, nameof(elapsedSeconds));
            if (isPaused)
                return 0;

            if (elapsedSeconds <= _remainingHitStopSeconds)
            {
                _remainingHitStopSeconds -= elapsedSeconds;
                return 0;
            }

            return Admit(elapsedSeconds - _remainingHitStopSeconds, _stepCap);
        }

        public void Advance(double elapsedSeconds, Func<bool> canStep, Action executeStep)
        {
            ValidateDuration(elapsedSeconds, nameof(elapsedSeconds));
            if (canStep == null) throw new ArgumentNullException(nameof(canStep));
            if (executeStep == null) throw new ArgumentNullException(nameof(executeStep));
            double eligible = Math.Max(0, elapsedSeconds - _remainingHitStopSeconds);
            _remainingHitStopSeconds = Math.Max(0, _remainingHitStopSeconds - elapsedSeconds);
            if (_remainingHitStopSeconds > 0) return;
            int executed = ExecutePending(_stepCap, canStep, executeStep);
            if (eligible == 0) return;
            if (_remainingHitStopSeconds > 0 || !canStep())
            {
                _log.RecordSimulationOverrun(eligible);
                return;
            }
            int budget = _stepCap - executed;
            _pendingSteps += Admit(eligible, budget);
            ExecutePending(budget, canStep, executeStep);
        }

        private int ExecutePending(int budget, Func<bool> canStep, Action executeStep)
        {
            int executed = 0;
            while (executed < budget && _pendingSteps > 0 && _remainingHitStopSeconds == 0 && canStep())
            {
                _pendingSteps--;
                executeStep();
                executed++;
            }
            return executed;
        }

        private int Admit(double eligible, int budget)
        {
            double admitted = Math.Min(eligible, AdmissionLimitSeconds);
            double converted = ConvertAdmittedTime(admitted);
            _remainingHitStopSeconds = 0;

            int wholeSteps = (int)Math.Floor(converted / StepSeconds);
            // Division can round up to an integer for an input below a step boundary.
            if (converted < wholeSteps * StepSeconds)
                wholeSteps--;

            // Take out the frame's whole steps before combining fractions to preserve the carried time.
            wholeSteps += AccumulateFraction(converted - wholeSteps * StepSeconds);
            int steps = Math.Min(wholeSteps, budget);
            double discarded = (eligible - admitted) + (wholeSteps - steps) * StepSeconds;
            if (discarded > 0)
                _log.RecordSimulationOverrun(discarded);

            return steps;
        }

        private double ConvertAdmittedTime(double admitted)
        {
            double converted = _convertAdmittedSeconds?.Invoke(admitted) ?? admitted;
            if (double.IsNaN(converted) || converted < 0 || converted > admitted)
                throw new InvalidOperationException("Converted seconds must be finite and within admission.");

            return converted;
        }

        private static void ValidateDuration(double seconds, string parameterName)
        {
            if (seconds < 0 || double.IsNaN(seconds) || double.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(parameterName);
        }

        private int AccumulateFraction(double fractionSeconds)
        {
            double larger = Math.Max(_remainderSeconds, fractionSeconds);
            double smaller = Math.Min(_remainderSeconds, fractionSeconds);
            // Compare the gap before adding so rounding cannot turn a sub-step sum into a whole step.
            double gap = StepSeconds - larger;
            if (smaller >= gap)
            {
                _remainderSeconds = smaller - gap;
                return 1;
            }

            _remainderSeconds = Math.Min(larger + smaller, LargestFractionSeconds);
            return 0;
        }
    }
}
