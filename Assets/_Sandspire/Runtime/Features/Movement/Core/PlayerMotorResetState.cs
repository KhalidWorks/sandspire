using System;
using Sandspire.Contracts;
using Sandspire.Foundation;

namespace Sandspire.Movement.Core
{
    public readonly struct PlayerMotorResetState
    {
        internal Vec2 Position { get; }
        internal Vec2 Velocity { get; }
        internal SupportContact Support { get; }
        internal Vec2 BoundsMin { get; }
        internal Vec2 BoundsMax { get; }
        internal float FallBelowY { get; }

        public PlayerMotorResetState(Vec2 position, Vec2 velocity, SupportContact support,
            (Vec2 Min, Vec2 Max, float FallBelowY) bounds)
        {
            if (!(bounds.Min.X < bounds.Max.X && bounds.Min.Y < bounds.Max.Y))
                throw new ArgumentException("Body bounds must enclose an area.", nameof(bounds));
            if (!(bounds.FallBelowY < position.Y))
                throw new ArgumentOutOfRangeException(nameof(bounds));
            (Position, Velocity, Support) = (position, velocity, support);
            (BoundsMin, BoundsMax, FallBelowY) = bounds;
        }

        internal SupportContact SupportFor(RoomAttemptId attempt)
        {
            if (!Support.HasSupport || !attempt.IsValid) return Support;
            return new SupportContact(new EntityId(attempt, Support.EntityId.Sequence),
                Support.Normal, Support.StepDisplacement);
        }
    }
}
