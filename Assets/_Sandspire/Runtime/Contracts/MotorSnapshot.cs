using Sandspire.Foundation;

namespace Sandspire.Contracts
{
    public readonly struct MotorSnapshot
    {
        public enum Motion : byte { Airborne, Grounded, WallContact, Dashing }

        public Vec2 Position { get; }
        public Vec2 Velocity { get; }
        public Motion State { get; }
        public DashId DashId { get; }
        // Retain the actual applied dash sample across steps while its effect lasts. Clear on reset.
        public InputSampleId DashSampleId { get; }

        public MotorSnapshot(Vec2 position, Vec2 velocity, Motion state, (DashId Id, InputSampleId SampleId) dash)
        {
            (Position, Velocity, State) = (position, velocity, state);
            (DashId, DashSampleId) = dash;
        }
    }
}
