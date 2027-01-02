using System.Collections.Generic;

namespace Sandspire.Content
{
    public sealed class BalanceSettings
    {
        public int BalanceVersion => Scoring.BalanceVersion;
        public MovementSettings Movement { get; }
        public CombatSettings Combat { get; }
        public SkillCaps Skills { get; }
        public ScoringSettings Scoring { get; }
        public TrainingFeelSettings Feel { get; }

        public BalanceSettings(MovementSettings movement, CombatSettings combat, SkillCaps skills,
            ScoringSettings scoring)
        {
            Movement = movement;
            Combat = combat;
            Skills = skills;
            Scoring = scoring;
        }

        internal BalanceSettings((MovementSettings Movement, CombatSettings Combat, SkillCaps Skills,
            ScoringSettings Scoring) settings, TrainingFeelSettings feel)
            : this(settings.Movement, settings.Combat, settings.Skills, settings.Scoring) => Feel = feel;

        public readonly struct MovementSettings
        {
            public DashSettings Dash { get; }
            public LocomotionSettings Locomotion { get; }
            public AimBudgetSettings AimBudget { get; }
            public AimAssistSettings AimAssist { get; }

            public MovementSettings(DashSettings dash, LocomotionSettings locomotion, AimBudgetSettings aimBudget,
                AimAssistSettings aimAssist) =>
                (Dash, Locomotion, AimBudget, AimAssist) = (dash, locomotion, aimBudget, aimAssist);
        }

        public readonly struct DashSettings
        {
            public DashMotion Motion { get; }
            public DashCharges Charges { get; }

            public DashSettings(DashMotion motion, DashCharges charges) =>
                (Motion, Charges) = (motion, charges);
        }

        public readonly struct DashMotion
        {
            public double DashMinDistance { get; }
            public double DashMaxDistance { get; }
            public double DashSpeed { get; }
            public double MinSwipeFraction { get; }
            public double MaxSwipeFraction { get; }

            public DashMotion(double dashMinDistance, double dashMaxDistance, double dashSpeed,
                (double Min, double Max) swipe = default) =>
                (DashMinDistance, DashMaxDistance, DashSpeed, MinSwipeFraction, MaxSwipeFraction) =
                    (dashMinDistance, dashMaxDistance, dashSpeed, swipe.Min, swipe.Max);
        }

        public readonly struct DashCharges
        {
            public int InitialCharges { get; }
            public int MaximumCharges { get; }
            public double RechargeInterval { get; }
            public int KillRefund { get; }

            public DashCharges(int initialCharges, int maximumCharges, double rechargeInterval, int killRefund) =>
                (InitialCharges, MaximumCharges, RechargeInterval, KillRefund) =
                    (initialCharges, maximumCharges, rechargeInterval, killRefund);
        }

        public readonly struct LocomotionSettings
        {
            public AirMotion Air { get; }
            public WalkingMotion Walking { get; }
            public double WalkBandFraction { get; }
            public double WalkHoldSeconds { get; }

            public LocomotionSettings(AirMotion air, WalkingMotion walking,
                (double Band, double Hold) input = default) =>
                (Air, Walking, WalkBandFraction, WalkHoldSeconds) = (air, walking, input.Band, input.Hold);
        }

        public readonly struct AirMotion
        {
            public double Gravity { get; }
            public double MaximumFallSpeed { get; }
            public double WallHoldDuration { get; }
            public double WallSlideSpeed { get; }

            public AirMotion(double gravity, double maximumFallSpeed, double wallHoldDuration, double wallSlideSpeed) =>
                (Gravity, MaximumFallSpeed, WallHoldDuration, WallSlideSpeed) =
                    (gravity, maximumFallSpeed, wallHoldDuration, wallSlideSpeed);
        }

        public readonly struct WalkingMotion
        {
            public double WalkingSpeed { get; }
            public double WalkingAcceleration { get; }
            public double WalkingDeceleration { get; }

            public WalkingMotion(double walkingSpeed, double walkingAcceleration, double walkingDeceleration) =>
                (WalkingSpeed, WalkingAcceleration, WalkingDeceleration) =
                    (walkingSpeed, walkingAcceleration, walkingDeceleration);
        }

        public readonly struct AimBudgetSettings
        {
            public double AimTimeScale { get; }
            public double AimBudget { get; }
            public double AimRefillAmount { get; }
            public double AimRefillInterval { get; }

            public AimBudgetSettings(double aimTimeScale, double aimBudget, double aimRefillAmount,
                double aimRefillInterval) =>
                (AimTimeScale, AimBudget, AimRefillAmount, AimRefillInterval) =
                    (aimTimeScale, aimBudget, aimRefillAmount, aimRefillInterval);
        }

        public readonly struct AimAssistSettings
        {
            public double AimStartScreenFraction { get; }
            public double AimAssistAngle { get; }
            public double AimAssistRange { get; }

            public int AimAssistDwellSteps { get; }

            public AimAssistSettings(double aimStartScreenFraction, double aimAssistAngle, double aimAssistRange,
                int aimAssistDwellSteps) =>
                (AimStartScreenFraction, AimAssistAngle, AimAssistRange, AimAssistDwellSteps) =
                    (aimStartScreenFraction, aimAssistAngle, aimAssistRange, aimAssistDwellSteps);
        }

        public readonly struct CombatSettings
        {
            public DefenseSettings Defense { get; }
            public HitSettings Hit { get; }
            public DamageSettings Damage { get; }
            public double ShieldRecoilDistance { get; }

            public CombatSettings(DefenseSettings defense, HitSettings hit, DamageSettings damage,
                double shieldRecoilDistance) =>
                (Defense, Hit, Damage, ShieldRecoilDistance) = (defense, hit, damage, shieldRecoilDistance);
        }

        public readonly struct DefenseSettings
        {
            public int InitialHearts { get; }
            public int MaximumHearts { get; }
            public double PostHitInvulnerability { get; }
            public double PlayerHitRadius { get; }

            public DefenseSettings(int initialHearts, int maximumHearts, double postHitInvulnerability,
                double playerHitRadius) =>
                (InitialHearts, MaximumHearts, PostHitInvulnerability, PlayerHitRadius) =
                    (initialHearts, maximumHearts, postHitInvulnerability, playerHitRadius);
        }

        public readonly struct HitSettings
        {
            public int HitStopMs { get; }
            public int KillingHitStopMs { get; }
            public double SwordHitReach { get; }
            public double StuckThresholdSeconds { get; }

            public HitSettings(int hitStopMs, int killingHitStopMs, double swordHitReach,
                double stuckThresholdSeconds = 0) =>
                (HitStopMs, KillingHitStopMs, SwordHitReach, StuckThresholdSeconds) =
                    (hitStopMs, killingHitStopMs, swordHitReach, stuckThresholdSeconds);
        }

        public readonly struct DamageSettings
        {
            public HitDamage Hits { get; }
            public int PitDamage { get; }

            public DamageSettings(HitDamage hits, int pitDamage) =>
                (Hits, PitDamage) = (hits, pitDamage);
        }

        public readonly struct HitDamage
        {
            public int EnemyHitDamage { get; }
            public int ProjectileDamage { get; }
            public int TrapDamage { get; }
            public int BossHeavyDamage { get; }

            public HitDamage(int enemyHitDamage, int projectileDamage, int trapDamage, int bossHeavyDamage) =>
                (EnemyHitDamage, ProjectileDamage, TrapDamage, BossHeavyDamage) =
                    (enemyHitDamage, projectileDamage, trapDamage, bossHeavyDamage);
        }

        public readonly struct SkillCaps
        {
            public double DirectSkillMultiplierCap { get; }
            public double IndirectDamageRatioCap { get; }
            public StatusCaps Status { get; }

            public SkillCaps(double directSkillMultiplierCap, double indirectDamageRatioCap, StatusCaps status) =>
                (DirectSkillMultiplierCap, IndirectDamageRatioCap, Status) =
                    (directSkillMultiplierCap, indirectDamageRatioCap, status);
        }

        public readonly struct StatusCaps
        {
            public int BarrierCap { get; }
            public double FreezeCap { get; }
            public StackCaps Stacks { get; }

            public StatusCaps(int barrierCap, double freezeCap, StackCaps stacks) =>
                (BarrierCap, FreezeCap, Stacks) = (barrierCap, freezeCap, stacks);
        }

        public readonly struct StackCaps
        {
            public int BurnStackCap { get; }
            public int ChillStackCap { get; }
            public int ElectricStackCap { get; }

            public StackCaps(int burnStackCap, int chillStackCap, int electricStackCap) =>
                (BurnStackCap, ChillStackCap, ElectricStackCap) = (burnStackCap, chillStackCap, electricStackCap);
        }

        public readonly struct ChainSettings
        {
            public double ChainReaimWindow { get; }
            public double ChainAirHold { get; }
            public double ChainKillInterval { get; }

            public ChainSettings(double chainReaimWindow, double chainAirHold, double chainKillInterval) =>
                (ChainReaimWindow, ChainAirHold, ChainKillInterval) =
                    (chainReaimWindow, chainAirHold, chainKillInterval);
        }

        public readonly struct ScoreTier
        {
            public int MinimumKills { get; }
            public double Multiplier { get; }

            public ScoreTier(int minimumKills, double multiplier) =>
                (MinimumKills, Multiplier) = (minimumKills, multiplier);
        }

        public readonly struct ScoringSettings
        {
            public int BalanceVersion { get; }
            public ChainSettings Chain { get; }
            public IReadOnlyList<ScoreTier> ScoreTiers { get; }

            public ScoringSettings(ChainSettings chain, ScoreTier[] scoreTiers, int balanceVersion = 0)
            {
                BalanceVersion = balanceVersion;
                Chain = chain;
                ScoreTiers = ContentSnapshot.Copy(scoreTiers);
            }
        }
    }
}
