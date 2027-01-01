using System;

namespace Sandspire.Movement.Core
{
    internal static class DashStepTransitions
    {
        internal static void Validate(double speed, (double Min, double Max) distances,
            (double Min, double Max) swipe,
            ((int Initial, int Capacity) Charges, (double Seconds, int KillRefund) Recharge) resources)
        {
            if (!(speed > 0 && speed <= float.MaxValue)) throw new ArgumentOutOfRangeException(nameof(speed));
            if (!(distances.Min > 0 && distances.Min <= distances.Max && distances.Max <= float.MaxValue))
                throw new ArgumentOutOfRangeException(nameof(distances));
            if (!(swipe.Min > 0 && swipe.Min < swipe.Max && swipe.Max <= 1))
                throw new ArgumentOutOfRangeException(nameof(swipe));
            ValidateResources(resources);
        }

        private static void ValidateResources(
            ((int Initial, int Capacity) Charges, (double Seconds, int KillRefund) Recharge) resources)
        {
            var charges = resources.Charges;
            var recharge = resources.Recharge;
            if (charges.Capacity < 1 || charges.Capacity > 4 || charges.Initial < 0 ||
                charges.Initial > charges.Capacity) throw new ArgumentOutOfRangeException(nameof(resources));
            if (!(recharge.Seconds >= 0.8 && recharge.Seconds <= 60) ||
                recharge.KillRefund < 0 || recharge.KillRefund > charges.Capacity)
                throw new ArgumentOutOfRangeException(nameof(resources));
        }
    }
}
