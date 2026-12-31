using System.Collections.Generic;

namespace Sandspire.Content
{
    public sealed class TrainingFeelSettings
    {
        public enum ChargeMode { Charged, Unlimited }
        public IReadOnlyList<double> CameraHeroHeightFractions { get; }
        public int DefaultCameraIndex { get; }
        public IReadOnlyList<double> AimTimeScales { get; }
        public int DefaultAimIndex { get; }
        public IReadOnlyList<(int NormalMs, int KillingMs)> TrainingHitStopOptions { get; }
        public int DefaultHitStopIndex { get; }
        public IReadOnlyList<ChargeMode> ChargeModes { get; }
        public int DefaultChargeModeIndex { get; }

        internal TrainingFeelSettings((double[] Values, int Index) camera, (double[] Values, int Index) aim,
            ((int NormalMs, int KillingMs)[] Values, int Index) hit, (ChargeMode[] Values, int Index) charge)
        {
            (CameraHeroHeightFractions, DefaultCameraIndex) = (ContentSnapshot.Copy(camera.Values), camera.Index);
            (AimTimeScales, DefaultAimIndex) = (ContentSnapshot.Copy(aim.Values), aim.Index);
            (TrainingHitStopOptions, DefaultHitStopIndex) = (ContentSnapshot.Copy(hit.Values), hit.Index);
            (ChargeModes, DefaultChargeModeIndex) = (ContentSnapshot.Copy(charge.Values), charge.Index);
        }
    }
}
