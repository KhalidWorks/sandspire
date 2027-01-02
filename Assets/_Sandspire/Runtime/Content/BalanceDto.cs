using System.Linq;
using Newtonsoft.Json.Linq;
using static Sandspire.Content.BalanceSettings;
using static Sandspire.Content.ContentMappingInput;

namespace Sandspire.Content
{
    internal static class BalanceDto
    {
        internal static BalanceSettings Map(ContentMappingInput data)
        {
            var version = data.Field("balance_version");
            if (version.Type != JTokenType.Integer)
                throw Error(version, "Use a JSON integer.");
            if (!string.Equals(version.ToString(), "1", System.StringComparison.Ordinal))
                throw Error(version, "Unsupported balance version; use supported version 1.");
            var movement = Movement(data);
            var combat = Combat(data);
            Validate(data, movement, combat);
            return data.Complete(new BalanceSettings((movement, combat, Skills(data), Scoring(data, 1)), Feel(data)));
        }

        private static TrainingFeelSettings Feel(ContentMappingInput root)
        {
            var d = root.Object("feel");
            var camera = Options(d, "camera_hero_height_fractions", 2, t => AuthoredNumbers.Number(t, 0.12, 0.15));
            var aim = Options(d, "aim_time_scales", 3, t => AuthoredNumbers.Number(t, 0.35, 0.6));
            var hit = Options(d, "training_hit_stop_options", 4, HitStop);
            var charge = Options(d, "charge_modes", 2, t => Choice(t, "charged", "unlimited") == "charged"
                ? TrainingFeelSettings.ChargeMode.Charged : TrainingFeelSettings.ChargeMode.Unlimited);
            return d.Complete(new TrainingFeelSettings(
                (camera, d.Integer("default_camera_index", 0, 1)), (aim, d.Integer("default_aim_index", 0, 2)),
                (hit, d.Integer("default_hit_stop_index", 0, 3)),
                (charge, d.Integer("default_charge_mode_index", 0, 1))));
        }

        private static T[] Options<T>(ContentMappingInput d, string name, int count, System.Func<JToken, T> map)
        {
            var token = d.Array(name, count, count);
            var values = token.Select(map).ToArray();
            if (values.Distinct().Count() != count) throw Error(token, "Use distinct options.");
            return values;
        }

        private static (int NormalMs, int KillingMs) HitStop(JToken token)
        {
            var d = new ContentMappingInput(token);
            int normal = d.Integer("normal_ms", 50, 90);
            int killing = d.Integer("killing_ms", 50, 100);
            if (killing < normal) throw Error(d.Field("killing_ms"), "Killing duration must be at least normal.");
            return d.Complete((normal, killing));
        }

        private static void Validate(ContentMappingInput d, MovementSettings m, CombatSettings c)
        {
            if (m.Dash.Motion.DashMinDistance > m.Dash.Motion.DashMaxDistance)
                throw Error(d.Field("dash_min_distance"), "Minimum distance must not exceed maximum.");
            if (m.Dash.Motion.MinSwipeFraction >= m.Dash.Motion.MaxSwipeFraction)
                throw Error(d.Field("dash_max_swipe_fraction"), "Maximum swipe must exceed minimum.");
            if (m.Dash.Charges.InitialCharges > m.Dash.Charges.MaximumCharges)
                throw Error(d.Field("initial_charges"), "Initial charges must not exceed capacity.");
            if (m.Dash.Charges.KillRefund > m.Dash.Charges.MaximumCharges)
                throw Error(d.Field("kill_refund"), "Refund must not exceed capacity.");
            if (c.Defense.InitialHearts > c.Defense.MaximumHearts)
                throw Error(d.Field("initial_hearts"), "Initial hearts must not exceed maximum.");
            if (m.AimBudget.AimRefillAmount > m.AimBudget.AimBudget)
                throw Error(d.Field("aim_refill_amount"), "Refill must not exceed budget.");
        }

        private static double Positive(ContentMappingInput d, string name, double maximum)
        {
            var token = d.Field(name);
            var value = AuthoredNumbers.Number(token, 0, maximum);
            return value > 0 ? value : throw Error(token, "Use a number greater than zero.");
        }

        private static MovementSettings Movement(ContentMappingInput data) => new MovementSettings(
            new DashSettings(
                new DashMotion(data.Number("dash_min_distance", 0, 100), data.Number("dash_max_distance", 0, 100),
                    data.Number("dash_speed", 0.001, 500),
                    (Positive(data, "dash_min_swipe_fraction", 1), Positive(data, "dash_max_swipe_fraction", 1))),
                new DashCharges(data.Integer("initial_charges", 0, 4), data.Integer("maximum_charges", 1, 4),
                    data.Number("recharge_interval", 0.8, 60), data.Integer("kill_refund", 0, 4))),
            new LocomotionSettings(
                new AirMotion(data.Number("gravity", 0, 500), data.Number("maximum_fall_speed", 0, 500),
                    data.Number("wall_hold_duration", 0, 60), data.Number("wall_slide_speed", 0, 500)),
                new WalkingMotion(data.Number("walking_speed", 0, 500), data.Number("walking_acceleration", 0, 500),
                    data.Number("walking_deceleration", 0, 500)),
                (Positive(data, "walk_band_fraction", 1), data.Number("walk_hold_seconds", 0, 60))),
            new AimBudgetSettings(data.Number("aim_time_scale", 0.001, 1), data.Number("aim_budget", 0, 60),
                data.Number("aim_refill_amount", 0, 60), data.Number("aim_refill_interval", 0.001, 60)),
            new AimAssistSettings(data.Number("aim_start_screen_fraction", 0, 1),
                data.Number("aim_assist_angle", 0, 180),
                data.Number("aim_assist_range", 0, 100),
                data.Integer("aim_assist_dwell_steps", 1, int.MaxValue)));

        private static CombatSettings Combat(ContentMappingInput data) => new CombatSettings(
            new DefenseSettings(data.Integer("initial_hearts", 1, 6), data.Integer("maximum_hearts", 1, 6),
                data.Number("post_hit_invulnerability", 0, 60), data.Number("player_hit_radius", 0, 100)),
            new HitSettings(data.Integer("hit_stop_ms", 0, 1000), data.Integer("killing_hit_stop_ms", 0, 1000),
                data.Number("sword_hit_reach", 0, 100), Positive(data, "stuck_threshold_seconds", 60)),
            new DamageSettings(new HitDamage(data.Integer("enemy_hit_damage", 0, 6),
                data.Integer("projectile_damage", 0, 6), data.Integer("trap_damage", 0, 6),
                data.Integer("boss_heavy_damage", 0, 6)), data.Integer("pit_damage", 0, 6)),
            data.Number("shield_recoil_distance", 0, 100));

        private static SkillCaps Skills(ContentMappingInput data) => new SkillCaps(
            data.Number("direct_skill_multiplier_cap", 1, 3), data.Number("indirect_damage_ratio_cap", 0, 0.5),
            new StatusCaps(data.Integer("barrier_cap", 0, 1), data.Number("freeze_cap", 0, 0.8),
                new StackCaps(data.Integer("burn_stack_cap", 0, 3), data.Integer("chill_stack_cap", 0, 3),
                    data.Integer("electric_stack_cap", 0, 2))));

        private static ScoringSettings Scoring(ContentMappingInput data, int version) => new ScoringSettings(
            new ChainSettings(data.Number("chain_reaim_window", 0, 60), data.Number("chain_air_hold", 0, 60),
                data.Number("chain_kill_interval", 0, 60)),
            data.Array("score_tiers", 5, 5).Select(Tier).ToArray(), version);

        private static ScoreTier Tier(JToken token)
        {
            var data = new ContentMappingInput(token);
            return data.Complete(new ScoreTier(data.Integer("minimum_kills", 1, 1000),
                data.Number("multiplier", 1, 100)));
        }
    }

    internal static class AuthoredNumbers
    {
        internal static double Number(this ContentMappingInput data, string name, double min, double max) =>
            Number(data.Field(name), min, max);

        internal static double Number(JToken token, double min, double max)
        {
            if (token.Type is not (JTokenType.Integer or JTokenType.Float))
                throw Error(token, "Use a JSON number.");
            double value = (double)token;
            if (double.IsNaN(value) || double.IsInfinity(value) || value < min || value > max)
                throw Error(token, $"Use a finite number between {min} and {max}.");
            return value;
        }

        internal static int Integer(this ContentMappingInput data, string name, int min, int max) =>
            Integer(data.Field(name), min, max);

        internal static int Integer(JToken token, int min, int max)
        {
            var value = EconomyDto.Whole(token, min);
            if (value > max) throw Error(token, $"Use a whole number between {min} and {max}.");
            return checked((int)value);
        }
    }
}
