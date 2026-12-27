namespace Sandspire.Contracts
{
    /// <summary>Signed world-space walk intent with neutral as the default.</summary>
    public enum WalkIntent : sbyte
    {
        Left = -1,
        Neutral = 0,
        Right = 1
    }
}
