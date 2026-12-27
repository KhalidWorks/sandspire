namespace Sandspire.Contracts
{
    public interface IChargeView
    {
        int Charges { get; }
        int Capacity { get; }
        bool IsUnlimited { get; }
    }
}
