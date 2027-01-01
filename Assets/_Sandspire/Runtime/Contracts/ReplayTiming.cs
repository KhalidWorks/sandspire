namespace Sandspire.Contracts
{
    public readonly struct ReplayTiming
    {
        public readonly (double Elapsed, double AdmittedScaled, double AimBudgetUnscaled) Seconds;
        public readonly (double UnscaledConsumedSeconds, double UnscaledRemainingSeconds) HitStop;
        public readonly (double SlowdownScale, bool Paused, int ExecutedSteps) Frame; // Includes zero-step frames.
        public ReplayTiming((double Elapsed, double AdmittedScaled, double AimBudgetUnscaled) seconds,
            (double UnscaledConsumedSeconds, double UnscaledRemainingSeconds) hitStop,
            (double SlowdownScale, bool Paused, int ExecutedSteps) frame)
            => (Seconds, HitStop, Frame) = (seconds, hitStop, frame);
    }
}
