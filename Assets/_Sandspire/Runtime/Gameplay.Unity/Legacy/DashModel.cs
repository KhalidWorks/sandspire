using System;
using UnityEngine;

namespace Sandspire.Core
{
    /// <summary>All tunable numbers for the dash feel. Lives inside the DashSettings asset.</summary>
    [Serializable]
    public class DashTuning
    {
        [Tooltip("Dash speed (units per second)")] public float dashSpeed = 26f;
        [Tooltip("Dash duration (seconds)")] public float dashDuration = 0.2f;
        [Tooltip("Fraction of dash velocity kept after the dash ends")] public float carryAfterDash = 0.25f;
        [Tooltip("Gravity (units/s^2)")] public float gravity = 35f;
        [Tooltip("Max falling speed")] public float maxFall = 20f;
        [Tooltip("Dash charges")] public int maxCharges = 2;
        [Tooltip("Unlimited dashes (no charges) - for A/B testing against charges")] public bool unlimited = false;
        [Tooltip("Charges refunded per target hit")] public int refundOnHit = 1;
        [Tooltip("Slash animation window after a hit (seconds)")] public float slashTime = 0.22f;
        [Tooltip("Minimum swipe length in screen fraction of the shorter side")] public float minSwipe = 0.04f;
        [Tooltip("Hit-stop duration (real seconds)")] public float hitStop = 0.07f;
        [Tooltip("Time scale during hit-stop")] public float hitStopScale = 0.05f;
        [Tooltip("Hero collision radius")] public float heroRadius = 0.45f;
        [Tooltip("Extra reach for hitting targets")] public float hitReach = 0.35f;
    }

    public enum HeroState { Grounded, Air, Dash }

    /// <summary>Pure game rules for the hero movement (no MonoBehaviour), so it can be unit tested.</summary>
    public class DashModel
    {
        public readonly DashTuning T;
        public int Charges { get; private set; }
        public HeroState State { get; private set; } = HeroState.Grounded;
        public Vector2 Velocity;
        public float DashTimeLeft { get; private set; }
        public float SlashTimeLeft { get; private set; }
        public bool IsSlashing => SlashTimeLeft > 0f;
        public int DashCount { get; private set; }

        public DashModel(DashTuning tuning)
        {
            T = tuning ?? new DashTuning();
            Charges = T.maxCharges;
        }

        /// <summary>Request a dash. Accepted in any state (also mid-air and mid-slash) as long as a charge remains.</summary>
        public bool TryDash(Vector2 dir)
        {
            if (dir.sqrMagnitude < 1e-6f) return false;
            if (!T.unlimited)
            {
                if (Charges <= 0) return false;
                Charges--;
            }
            DashCount++;
            Velocity = dir.normalized * T.dashSpeed;
            DashTimeLeft = T.dashDuration;
            State = HeroState.Dash;
            return true;
        }

        public void OnTargetHit()
        {
            Charges = Mathf.Min(T.maxCharges, Charges + T.refundOnHit);
            SlashTimeLeft = T.slashTime;
        }

        public void Land()
        {
            if (State == HeroState.Dash && Velocity.y > 0f) return; // dashing upward off a floor is not a landing
            State = HeroState.Grounded;
            Velocity = Vector2.zero;
            DashTimeLeft = 0f;
            Charges = T.maxCharges;
        }

        public void LeaveGround()
        {
            if (State == HeroState.Grounded) State = HeroState.Air;
        }

        public void Tick(float dt)
        {
            if (SlashTimeLeft > 0f) SlashTimeLeft = Mathf.Max(0f, SlashTimeLeft - dt);
            switch (State)
            {
                case HeroState.Dash:
                    DashTimeLeft -= dt;
                    if (DashTimeLeft <= 0f)
                    {
                        DashTimeLeft = 0f;
                        Velocity *= T.carryAfterDash;
                        State = HeroState.Air;
                    }
                    break;
                case HeroState.Air:
                    Velocity.y = Mathf.Max(Velocity.y - T.gravity * dt, -T.maxFall);
                    break;
            }
        }

        public void ResetTo()
        {
            State = HeroState.Grounded;
            Velocity = Vector2.zero;
            DashTimeLeft = 0f;
            SlashTimeLeft = 0f;
            Charges = T.maxCharges;
        }
    }
}
