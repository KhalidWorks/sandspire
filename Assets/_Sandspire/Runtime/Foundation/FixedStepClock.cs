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
        private double _remainderSeconds;

        public FixedStepClock(ISimulationLog log, int stepCap = DefaultStepCap)
        {
            _log = log ?? throw new ArgumentNullException(nameof(log));
            if (stepCap < 1 || stepCap > DefaultStepCap)
                throw new ArgumentOutOfRangeException(nameof(stepCap));

            _stepCap = stepCap;
        }

        public double InterpolationFraction => _remainderSeconds / StepSeconds;

        // Returns the number of fixed steps the host should execute for this frame.
        public int Advance(double elapsedSeconds)
        {
            if (elapsedSeconds < 0 || double.IsNaN(elapsedSeconds) || double.IsInfinity(elapsedSeconds))
                throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));

            double admitted = Math.Min(elapsedSeconds, AdmissionLimitSeconds);
            int wholeSteps = (int)Math.Floor(admitted / StepSeconds);
            // Division can round up to an integer for an input below a step boundary.
            if (admitted < wholeSteps * StepSeconds)
                wholeSteps--;

            // Take out the frame's whole steps before combining fractions to preserve the carried time.
            wholeSteps += AccumulateFraction(admitted - wholeSteps * StepSeconds);
            int steps = Math.Min(wholeSteps, _stepCap);
            double discarded = (elapsedSeconds - admitted) + (wholeSteps - steps) * StepSeconds;
            if (discarded > 0)
                _log.RecordSimulationOverrun(discarded);

            return steps;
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
