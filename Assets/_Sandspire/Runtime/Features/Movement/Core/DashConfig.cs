namespace Sandspire.Movement.Core
{
    public readonly struct DashConfig
    {
        public double Speed { get; }
        public (double Min, double Max) Distances { get; }
        public (double Min, double Max) SwipeFractions { get; }
        public (int Initial, int Capacity) Charges { get; }
        public (double Seconds, int KillRefund) Recharge { get; }

        public DashConfig(double speed, (double Min, double Max) distances,
            (double Min, double Max) swipeFractions,
            ((int Initial, int Capacity) Charges, (double Seconds, int KillRefund) Recharge) resources)
        {
            DashStepTransitions.Validate(speed, distances, swipeFractions, resources);
            Speed = speed;
            Distances = distances;
            SwipeFractions = swipeFractions;
            Charges = resources.Charges;
            Recharge = resources.Recharge;
        }
    }
}
