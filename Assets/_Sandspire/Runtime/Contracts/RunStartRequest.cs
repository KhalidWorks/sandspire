namespace Sandspire.Contracts
{
    /// <summary>Inputs to run creation. Runs records the seed for save and replay.</summary>
    public readonly struct RunStartRequest
    {
        public ulong Seed { get; }

        public RunStartRequest(ulong seed)
        {
            Seed = seed;
        }
    }
}
