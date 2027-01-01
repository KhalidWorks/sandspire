namespace Sandspire.Contracts {
    public interface IReplayTraceReader {
        public enum Result { Invalid, Success, Incompatible, EndOfTrace, SinkRejected }
        // Reject unknown versions and mismatches before returning the validated recorded Start.
        Result ReadHeader(in ReplayTraceHeader expected, out ReplayTraceHeader recorded);
        // After header success and sink begin, validate the next record before dispatching it once.
        Result ReadNext(IReplayTraceWriter sink);
    }
}
