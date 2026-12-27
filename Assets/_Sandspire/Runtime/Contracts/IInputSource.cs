namespace Sandspire.Contracts
{
    // Composition may register the source as a training reset participant when it wires the adapter.
    public interface IInputSource : ITrainingResetParticipant
    {
        // Begin capture from fresh touch-downs only.
        void Activate();
        void Sample(double unscaledElapsedSeconds);
        // Deactivation, training reset and layout invalidation clear capture and pending walk/aim
        // without synthesizing release. Held touches require a fresh down before recapture.
        void Deactivate();
        void InvalidateLayout();
    }
}
