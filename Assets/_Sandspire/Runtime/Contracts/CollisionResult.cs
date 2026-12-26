namespace Sandspire.Contracts
{
    /// <summary>Contact data for the queried step. The default represents a complete miss.</summary>
    public readonly struct CollisionResult
    {
        /// <summary>Blocking contact, with an invalid ID on a miss.</summary>
        public CollisionBarrier Barrier { get; }
        /// <summary>Support contact at the sweep endpoint, with an invalid ID if absent.</summary>
        public SupportContact Support { get; }
        /// <summary>Number of entries written from index zero, between zero and the span length inclusive.</summary>
        public int CandidatesWritten { get; }
        /// <summary>True if storage was insufficient. Treat the entire result as incomplete.</summary>
        public bool InsufficientCandidateCapacity { get; }

        public CollisionResult(
            CollisionBarrier barrier, SupportContact support,
            int candidatesWritten, bool insufficientCandidateCapacity)
        {
            Barrier = barrier;
            Support = support;
            CandidatesWritten = candidatesWritten;
            InsufficientCandidateCapacity = insufficientCandidateCapacity;
        }
    }
}
