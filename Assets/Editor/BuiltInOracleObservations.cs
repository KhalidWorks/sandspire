using Sandspire.Core;
using UnityEngine;

namespace Sandspire.Editor
{
    /// <summary>Copied values from synchronous Editor replay notifications.</summary>
    public static class BuiltInOracleObservations
    {
        public readonly struct Step
        {
            /// <summary>One-based order within the current Update call.</summary>
            public readonly int Order;
            public readonly Vector3 PreviousPosition, Position;
            public readonly Vector2 Velocity;
            public readonly HeroState State;
            public readonly int Charges, MaxCharges, DashCount;
            public readonly bool UnlimitedCharges;
            public readonly float DashTimeLeft, SlashTimeLeft;

            internal Step(int order, Vector3 previousPosition, BuiltInHeroOracle hero)
            {
                var model = hero.Model;
                Order = order;
                PreviousPosition = previousPosition;
                Position = hero.Position;
                Velocity = model.Velocity;
                State = model.State;
                Charges = model.Charges;
                MaxCharges = model.T.maxCharges;
                DashCount = model.DashCount;
                UnlimitedCharges = model.T.unlimited;
                DashTimeLeft = model.DashTimeLeft;
                SlashTimeLeft = model.SlashTimeLeft;
            }
        }

        /// <summary>One swept hit and its response, delivered in movement segment order.</summary>
        public readonly struct ContactResponse
        {
            /// <summary>Collider identity scoped to the isolated replay.</summary>
            public readonly EntityId ColliderId;
            public readonly Vector3 HitPoint, RawNormal;
            public readonly bool Landed;
            public readonly Vector3 Remainder;
            public readonly Vector2 Velocity;

            internal ContactResponse(RaycastHit hit, bool landed, Vector3 remainder, Vector2 velocity)
            {
                ColliderId = hit.colliderEntityId;
                HitPoint = hit.point;
                RawNormal = hit.normal;
                Landed = landed;
                Remainder = remainder;
                Velocity = velocity;
            }
        }
    }
}
