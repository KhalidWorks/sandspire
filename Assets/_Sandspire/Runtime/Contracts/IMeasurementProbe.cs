using Sandspire.Foundation;

namespace Sandspire.Contracts
{
    public interface IMeasurementProbe
    {
        void MarkCaptured(InputSampleId sampleId);

        // Mark when the command takes effect, including a buffered dash that starts later.
        void MarkApplied(InputSampleId sampleId, SimCommandKind kind);
        // Include commands dropped during overflow or lifecycle cleanup.
        void MarkRejected(InputSampleId sampleId, SimCommandKind kind);
        void MarkReplaced(InputSampleId supersededSampleId, InputSampleId replacementSampleId);

        // Mark first actual presentation of the applied effect, including hiding a preview on cancel.
        void MarkPresented(InputSampleId sampleId);

        // Only actual steps, excluding control boundaries and zero-step frames.
        void MarkStepBegin(RoomAttemptId attempt, int stepIndex);
        void MarkStepEnd(RoomAttemptId attempt, int stepIndex);
    }
}
