namespace Sandspire.Contracts
{
    public interface IAimStateView
    {
        bool IsAiming { get; }

        // Applied displacement in signed 1/4096 safe-area widths.
        short AimX { get; }
        short AimY { get; }

        // Last applied aim command's sample, including cancel. Reset clears it.
        InputSampleId AppliedAimSampleId { get; }
    }
}
