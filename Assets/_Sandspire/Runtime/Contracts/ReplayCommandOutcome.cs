namespace Sandspire.Contracts
{
    public enum ReplayCommandOutcome : byte {
        Applied = 1,
        Rejected = 2,
        Replaced = 3,
        Dropped = 4
    }
}
