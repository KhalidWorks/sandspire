namespace Sandspire.Contracts
{
    /// <summary>Explicit discriminants for copied simulation input.</summary>
    public enum SimCommandKind : byte
    {
        Walk = 0,
        AimStart = 1,
        AimUpdate = 2,
        AimCancel = 3,
        AimRelease = 4,
        Pause = 5,
        Resume = 6,
        Recenter = 7
    }
}
