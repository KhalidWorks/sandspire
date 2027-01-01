using Sandspire.Foundation;
namespace Sandspire.Contracts {
    public interface IReplayTraceWriter {
        bool TryBegin(in ReplayTraceHeader header); // Begin first. Abort on any false, including overflow.
        bool TryWriteCommand(in ReplayPosition at, in SimCommand submission);
        bool TryWriteOutcome(in ReplayPosition at, (ulong SubmissionSequence, InputSampleId Sample,
            ReplayCommandOutcome Status) outcome, (DashId? Dash, EntityId? Entity, EventId? Event) correlation);
        bool TryWriteTiming(in ReplayPosition at, in ReplayTiming timing);
        bool TryWriteReset(in ReplayPosition replacedAttemptOutsideStep, in ReplayEntryState freshEntryInSameRoom);
        bool TryWriteSettings(in ReplayPosition at, in ReplayFeelSettings settings);
    }
}
