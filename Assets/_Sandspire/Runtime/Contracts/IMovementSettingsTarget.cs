namespace Sandspire.Contracts
{
    public interface IMovementSettingsTarget
    {
        // Apply at the simulation boundary.
        void ApplyWalkConfig(WalkConfig config);
    }
}
