using System;
using Sandspire.Contracts;
using Sandspire.Foundation;

namespace Sandspire.Movement.Core
{
    internal struct WallAttachment
    {
        private readonly double _holdSeconds;
        private readonly float _slideSpeed;
        private EntityId _wall;
        private double _remaining;

        internal WallAttachment(double holdSeconds, float slideSpeed) : this()
        {
            if (!(holdSeconds >= 0 && holdSeconds < double.PositiveInfinity))
                throw new ArgumentOutOfRangeException(nameof(holdSeconds));
            if (!(slideSpeed >= 0 && slideSpeed < float.PositiveInfinity))
                throw new ArgumentOutOfRangeException(nameof(slideSpeed));
            (_holdSeconds, _slideSpeed) = (holdSeconds, slideSpeed);
        }

        internal static bool IsWall(SupportContact support) =>
            support.HasSupport && support.Normal.Y == 0 && support.Normal.X != 0;

        internal static bool Matches(SupportContact attached, SupportContact observed) =>
            IsWall(attached) && IsWall(observed) && attached.EntityId.Equals(observed.EntityId) &&
            attached.Normal.X == observed.Normal.X;

        internal static SupportContact Resolve(CollisionSweep.Result result, Vec2 requested, SupportContact attached)
        {
            SupportContact observed = result.Support;
            if (Matches(attached, observed)) return observed;
            var barrier = result.Barrier;
            if (!IsWall(observed) || !barrier.EntityId.Equals(observed.EntityId)) return default;
            return barrier.Normal.Y == 0 && barrier.Normal.X == observed.Normal.X &&
                Vec2.Dot(requested, barrier.Normal) < 0 ? observed : default;
        }

        internal Vec2 Advance(SupportContact contact, double seconds, out Vec2 velocity)
        {
            if (!_wall.Equals(contact.EntityId))
            {
                _wall = contact.EntityId;
                _remaining = _holdSeconds;
            }
            // Keep an exact step boundary from drifting into a fractional slide due to roundoff.
            double slideSeconds = Math.Max(0, seconds - _remaining);
            if (_remaining > 0 && slideSeconds < 1e-12) slideSeconds = 0;
            _remaining = Math.Max(0, _remaining - seconds);
            velocity = slideSeconds > 0 ? new Vec2(0, -_slideSpeed) : Vec2.Zero;
            return velocity * (float)slideSeconds +
                contact.StepDisplacement * (float)(seconds / FixedStepClock.StepSeconds);
        }

        internal void Detach()
        {
            _wall = default;
            _remaining = 0;
        }
    }
}
