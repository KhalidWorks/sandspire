namespace Sandspire.Contracts
{
    // Full applied snapshot at entry or at the effective ReplayPosition of a setting change.
    public readonly struct ReplayFeelSettings
    {
        public readonly WalkConfig Walk;
        public readonly double AimTimeScale;
        public readonly double NormalHitStopSeconds;
        public readonly double KillingHitStopSeconds;
        public ReplayFeelSettings(WalkConfig walk, double aimTimeScale, double normalHitStopSeconds,
            double killingHitStopSeconds)
            => (Walk, AimTimeScale, NormalHitStopSeconds, KillingHitStopSeconds) =
                (walk, aimTimeScale, normalHitStopSeconds, killingHitStopSeconds);
    }
}
