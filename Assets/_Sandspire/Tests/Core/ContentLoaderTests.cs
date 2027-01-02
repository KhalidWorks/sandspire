using System.Linq;
using NUnit.Framework;
using Sandspire.Content;
using Sandspire.Contracts;
namespace Sandspire.Tests.Core
{
    public sealed class ContentLoaderTests
    {
        private const string Source = "fixture";
        private const string Enemy = @"{""id"":""E02"",""localization_key"":""enemy_fixture"",""faction"":""qarin"",
            ""first_tower_id"":""T02"",""durability"":{""base_sword_hits"":2},
            ""behavior_modules"":[{""type"":""approach"",""parameters"":{""trigger_distance"":7,""speed"":3.25}}]}";
        private const string Skill = @"{""id"":""F03"",""localization_key"":""skill_fixture"",""family"":""fire"",
            ""rarity"":""rare"",""first_tower_id"":""T02"",""levels"":[
            {""level"":1,""effect"":{""type"":""immediate"",""effects"":{""burn_marks"":1}}},
            {""level"":2,""effect"":{""type"":""persistent"",""effects"":{""damage_ratio"":0.25}}},
            {""level"":3,""effect"":{""type"":""persistent"",""effects"":{""burn_marks"":3}}}]}";
        public const string Balance = @"{""balance_version"":1,""walk_band_fraction"":0.3,
            ""walk_hold_seconds"":0.2,""dash_min_swipe_fraction"":0.05,""dash_max_swipe_fraction"":0.4,
            ""stuck_threshold_seconds"":7,""dash_min_distance"":1.25,""dash_max_distance"":4.5,""dash_speed"":21.5,
            ""initial_charges"":1,""maximum_charges"":3,""recharge_interval"":1.25,""kill_refund"":1,
            ""gravity"":12,""maximum_fall_speed"":18,""wall_hold_duration"":0.5,""wall_slide_speed"":2,
            ""aim_time_scale"":0.25,""aim_budget"":2,""aim_refill_amount"":1,""aim_refill_interval"":2,
            ""initial_hearts"":3,""maximum_hearts"":5,""hit_stop_ms"":35,""killing_hit_stop_ms"":75,
            ""post_hit_invulnerability"":1.25,""player_hit_radius"":0.5,""sword_hit_reach"":1.25,
            ""enemy_hit_damage"":1,""projectile_damage"":2,""trap_damage"":1,""boss_heavy_damage"":3,""pit_damage"":2,
            ""shield_recoil_distance"":1,""walking_speed"":4,""walking_acceleration"":12,""walking_deceleration"":9,
            ""aim_start_screen_fraction"":0.75,""aim_assist_angle"":10,""aim_assist_range"":11,
            ""aim_assist_dwell_steps"":2,
            ""chain_reaim_window"":0.25,""chain_air_hold"":0.5,""chain_kill_interval"":1.5,
            ""score_tiers"":[{""minimum_kills"":1,""multiplier"":1},{""minimum_kills"":2,""multiplier"":1.25},
            {""minimum_kills"":3,""multiplier"":1.5},{""minimum_kills"":4,""multiplier"":2},
            {""minimum_kills"":5,""multiplier"":2.5}],""direct_skill_multiplier_cap"":2.5,
            ""indirect_damage_ratio_cap"":0.25,""barrier_cap"":1,""freeze_cap"":0.5,
            ""burn_stack_cap"":3,""chill_stack_cap"":2,""electric_stack_cap"":1,
            ""feel"": {""camera_hero_height_fractions"": [0.15, 0.12], ""default_camera_index"": 1,
            ""aim_time_scales"": [0.6, 0.35, 0.5], ""default_aim_index"": 2,
            ""training_hit_stop_options"": [{""normal_ms"": 50, ""killing_ms"": 100},
            {""normal_ms"": 60, ""killing_ms"": 100}, {""normal_ms"": 70, ""killing_ms"": 100},
            {""normal_ms"": 90, ""killing_ms"": 100}], ""default_hit_stop_index"": 2,
            ""charge_modes"": [""unlimited"", ""charged""], ""default_charge_mode_index"": 1}}";
        private const string Room = @"{""id"":""T02-01"",""tower_id"":""T02"",""room_role"":""combat"",
            ""difficulty_budget"":2.75,""enemy_pool"":[""E03"",""E02""],""enemy_layouts"":[[""E03"",""E02""],[""E02""]],
            ""platform_layout"":""ledge"",""hazard_set"":[""gust"",""pit""],""required_capabilities"":[""dash""],
            ""branch_type"":""normal"",""reward_profile"":""fixture"",""mechanical_challenge"":""jump"",
            ""validation_version"":9223372036854775809}";
        private const string Boss = @"{""id"":""M02"",""tower_id"":""T02"",""localization_key"":""boss_fixture"",
            ""base_sword_hits"":7,""exposure_seconds"":1.75,""phases"":[{""start_health_fraction"":1,
            ""attack_patterns"":[{""type"":""melee"",""parameters"":{""telegraph_seconds"":1,""recovery_seconds"":1}},
            {""type"":""area"",""parameters"":{""telegraph_seconds"":0.75,""recovery_seconds"":2}}]}]}";
        [Test]
        public void Load_MapsAllSevenContentTypes()
        {
            IContentLoader loader = new ContentLoader();
            var module = Load<EnemyDefinition>(loader, Enemy).BehaviorModules[0];
            Assert.That(((EnemyDefinition.BehaviorModule.Approach)module).Speed, Is.EqualTo(3.25));
            var skill = Load<SkillDefinition>(loader, Skill);
            Assert.That(skill.Levels[0].Effects.Marks.BurnMarks, Is.EqualTo(1));
            Assert.That(skill.Levels[0].Effects.Damage.DamageRatio, Is.Null);
            var balance = Load<BalanceSettings>(loader, Balance);
            Assert.That(balance.Movement.Dash.Motion.DashMinDistance, Is.EqualTo(1.25));
            var layout = Load<RoomTemplateDefinition>(loader, Room).Layout;
            Assert.That(layout.HazardSet, Is.EqualTo(new[] { "gust", "pit" }));
            Assert.That(layout.ValidationVersion.ToString(), Is.EqualTo("9223372036854775809"));
            Assert.That(Load<TowerDefinition>(loader, Tower()).Branches[1].AfterRoom, Is.EqualTo(8));
            Assert.That(Load<BossDefinition>(loader, Boss).Phases[0].AttackPatterns[1].Type, Is.EqualTo("area"));
            Assert.That(Load<EconomyBalance>(loader, Economy()).OrdinaryRooms[0].Gold.ToString(),
                Is.EqualTo("9223372036854775809"));
        }
        [TestCase(@"""faction""", @"""Faction""", "faction", "required")]
        [TestCase(@"""faction"":", @"""extra"":0,""faction"":", "extra", "unrecognized")]
        [TestCase(@"""id"":""E02""", @"""id"":null", "id", "string")]
        [TestCase("E02", "E29", "id", "matching")]
        [TestCase("approach", "unknown", "behavior_modules[0].type", "supported")]
        [TestCase("3.25", @"""3.25""", "behavior_modules[0].parameters.speed", "number")]
        [TestCase("3.25", "101", "behavior_modules[0].parameters.speed", "between")]
        [TestCase(@"""base_sword_hits"":2", @"""base_sword_hits"":2.5", "durability.base_sword_hits", "integer")]
        [TestCase(@"""base_sword_hits"":2", @"""base_sword_hits"":9223372036854775809", "durability.base_sword_hits",
            "between")]
        public void Load_RejectsInvalidFieldsWithDiagnostic(string from, string to, string path, string clue)
        {
            var result = new ContentLoader().Load<EnemyDefinition>(new(Enemy.Replace(from, to), Source));
            AssertInvalid(result, Source, path);
            Assert.That(result.Message, Does.Contain(clue));
        }
        [TestCase(null, null)]
        [TestCase("", Source)]
        [TestCase(@"{""id"":1,""id"":2}", Source)]
        [TestCase(@"{""id"":", Source)]
        public void Load_RejectsInvalidTextAndUnsupportedType(string text, string source)
        {
            var request = new ContentLoadRequest(text, source);
            var reader = ContentJsonReader.Read(request);
            var loader = new ContentLoader();
            var result = loader.Load<EnemyDefinition>(request);
            AssertInvalid(result, reader.SourceLabel, reader.FieldLocation);
            Assert.That(result.Message, Is.EqualTo(reader.Message));
            AssertInvalid(loader.Load<string>(request), source, "$");
        }
        [Test]
        public void Load_MapsVersionedBalanceWithAuthoredUnits()
        {
            var balance = Load<BalanceSettings>(new ContentLoader(), Balance);
            Assert.That(balance.BalanceVersion, Is.EqualTo(1));
            Assert.That(balance.Movement.Locomotion.Walking.WalkingAcceleration, Is.EqualTo(12));
            Assert.That(balance.Movement.Locomotion.Walking.WalkingDeceleration, Is.EqualTo(9));
            Assert.That(balance.Movement.Dash.Charges.RechargeInterval, Is.EqualTo(1.25));
            Assert.That(balance.Combat.Hit.HitStopMs, Is.EqualTo(35));
            Assert.That(balance.Combat.Hit.StuckThresholdSeconds, Is.EqualTo(7));
            Assert.That(balance.Movement.Dash.Motion.MinSwipeFraction, Is.EqualTo(0.05));
            Assert.That(balance.Movement.Dash.Motion.MaxSwipeFraction, Is.EqualTo(0.4));
        }
        [TestCase(@"""balance_version"":1,", "", "balance_version", "required")]
        [TestCase(@"""balance_version"":1", @"""balance_version"":1.5", "balance_version", "integer")]
        [TestCase(@"""balance_version"":1", @"""balance_version"":2", "balance_version", "version 1")]
        [TestCase(@"""balance_version"":1", @"""extra"":1,""balance_version"":1", "extra", "unrecognized")]
        [TestCase(@"""dash_speed"":21.5", @"""dash_speed"":""fast""", "dash_speed", "number")]
        [TestCase(@"""dash_speed"":21.5", @"""dash_speed"":501", "dash_speed", "between")]
        [TestCase(@"""dash_min_distance"":1.25", @"""dash_min_distance"":5", "dash_min_distance", "maximum")]
        [TestCase(@"""initial_charges"":1", @"""initial_charges"":4", "initial_charges", "capacity")]
        [TestCase(@"""kill_refund"":1", @"""kill_refund"":4", "kill_refund", "capacity")]
        [TestCase(@"""initial_hearts"":3", @"""initial_hearts"":6", "initial_hearts", "maximum")]
        [TestCase(@"""aim_refill_amount"":1", @"""aim_refill_amount"":3", "aim_refill_amount", "budget")]
        [TestCase(@"""stuck_threshold_seconds"":7", @"""stuck_threshold_seconds"":0",
            "stuck_threshold_seconds", "zero")]
        [TestCase(@"""dash_min_swipe_fraction"":0.05", @"""dash_min_swipe_fraction"":0",
            "dash_min_swipe_fraction", "zero")]
        [TestCase(@"""dash_max_swipe_fraction"":0.4", @"""dash_max_swipe_fraction"":1.1",
            "dash_max_swipe_fraction", "between")]
        [TestCase(@"""dash_min_swipe_fraction"":0.05", @"""dash_min_swipe_fraction"":0.4",
            "dash_max_swipe_fraction", "minimum")]
        [TestCase(@"""aim_assist_dwell_steps"":2,", "", "aim_assist_dwell_steps", "required")]
        [TestCase("steps\":2", "steps\":0", "aim_assist_dwell_steps", "at least")]
        [TestCase("steps\":2", "steps\":-1", "aim_assist_dwell_steps", "at least")]
        [TestCase("steps\":2", "steps\":1.5", "aim_assist_dwell_steps", "integer")]
        [TestCase("steps\":2", "steps\":2147483648", "aim_assist_dwell_steps", "between")]
        public void Load_RejectsInvalidBalanceWithDiagnostic(string from, string to, string path, string clue)
        {
            var result = new ContentLoader().Load<BalanceSettings>(new(Balance.Replace(from, to), Source));
            AssertInvalid(result, Source, path);
            Assert.That(result.Message, Does.Contain(clue));
        }
        [Test]
        public void Load_MapsTrainingFeelOptionsAndDefaults()
        {
            var feel = Load<BalanceSettings>(new ContentLoader(), Balance).Feel;
            Assert.That(feel.CameraHeroHeightFractions, Is.EqualTo(new[] { 0.15, 0.12 }));
            Assert.That(feel.DefaultCameraIndex, Is.EqualTo(1));
            Assert.That(feel.AimTimeScales, Is.EqualTo(new[] { 0.6, 0.35, 0.5 }));
            Assert.That(feel.DefaultAimIndex, Is.EqualTo(2));
            Assert.That(feel.TrainingHitStopOptions, Is.EqualTo(new[] { (50, 100), (60, 100), (70, 100), (90, 100) }));
            Assert.That(feel.DefaultHitStopIndex, Is.EqualTo(2));
            Assert.That(feel.ChargeModes, Is.EqualTo(new[]
                { TrainingFeelSettings.ChargeMode.Unlimited, TrainingFeelSettings.ChargeMode.Charged }));
            Assert.That(feel.DefaultChargeModeIndex, Is.EqualTo(1));
        }
        [TestCase(@"""feel"": {", @"""other"": {", "feel", "required")]
        [TestCase(@"""default_camera_index"": 1,", "", "feel.default_camera_index", "required")]
        [TestCase("[0.15, 0.12]", "[0.15]", "feel.camera_hero_height_fractions", "array")]
        [TestCase("[0.15, 0.12]", "[0.15, 0.15]", "feel.camera_hero_height_fractions", "distinct")]
        [TestCase("[0.15, 0.12]", "[0.15, 0.11]", "feel.camera_hero_height_fractions[1]", "between")]
        [TestCase("[0.6, 0.35, 0.5]", "[0.6, true, 0.5]", "feel.aim_time_scales[1]", "number")]
        [TestCase(@"""default_aim_index"": 2", @"""default_aim_index"": -1", "feel.default_aim_index", "integer")]
        [TestCase(@"""default_aim_index"": 2", @"""default_aim_index"": 1.5", "feel.default_aim_index", "integer")]
        [TestCase(@"""default_aim_index"": 2", @"""default_aim_index"": 3", "feel.default_aim_index", "between")]
        [TestCase(@"""normal_ms"": 50", @"""normal_ms"": 49",
            "feel.training_hit_stop_options[0].normal_ms", "at least")]
        [TestCase(@"""killing_ms"": 100", @"""killing_ms"": 49",
            "feel.training_hit_stop_options[0].killing_ms", "at least")]
        [TestCase(@"""killing_ms"": 100", @"""killing_ms"": 101",
            "feel.training_hit_stop_options[0].killing_ms", "between")]
        [TestCase(@"""normal_ms"": 50", @"""normal_ms"": 50.5",
            "feel.training_hit_stop_options[0].normal_ms", "integer")]
        [TestCase(@"""normal_ms"": 60, ""killing_ms"": 100", @"""normal_ms"": 60, ""killing_ms"": 50",
            "feel.training_hit_stop_options[1].killing_ms", "normal")]
        [TestCase(@"""unlimited""", @"""other""", "feel.charge_modes[0]", "one of")]
        [TestCase(@"""feel"": {", @"""feel"": {""extra"": 1,", "feel.extra", "unrecognized")]
        [TestCase(@"""normal_ms"": 50", @"""extra"": 1, ""normal_ms"": 50",
            "feel.training_hit_stop_options[0].extra", "unrecognized")]
        [TestCase(@"""balance_version"":1", @"""extra"":1,""balance_version"":1", "extra", "unrecognized")]
        public void Load_RejectsInvalidTrainingFeelWithDiagnostic(string from, string to, string path, string clue)
        {
            var result = new ContentLoader().Load<BalanceSettings>(new(Balance.Replace(from, to), Source));
            AssertInvalid(result, Source, path);
            Assert.That(result.Message, Does.Contain(clue));
        }
        private static void AssertInvalid<T>(ContentLoadResult<T> result, string source, string path)
        {
            Assert.That(result.IsInvalidContent, Is.True);
            Assert.That(result.TryGetValue(out _), Is.False);
            Assert.That(result.SourceLabel, Is.EqualTo(source));
            Assert.That(result.FieldLocation, Is.EqualTo(path));
            Assert.That(result.Message, Is.Not.Empty);
        }
        private static T Load<T>(IContentLoader loader, string text)
        {
            var result = loader.Load<T>(new(text, Source));
            Assert.That(result.TryGetValue(out var value), Is.True, $"{result.FieldLocation} {result.Message}");
            return value;
        }
        private static string Tower() => @"{""id"":""T02"",""localization_key"":""tower_fixture"",""rooms"":[" +
            string.Join(",", Enumerable.Repeat(@"""T02-01""", 12)) + @"],
            ""mini_boss_id"":""M02"",""final_boss_id"":""B02"",
            ""branches"":[{""after_room"":4,""safe_room_id"":""T02-05"",""risky_room_id"":""T02-06""},
            {""after_room"":8,""safe_room_id"":""T02-09"",""risky_room_id"":""T02-10""}]}";
        private static string Economy() => @"{""tower_id"":""T02"",""ordinary_rooms"":[" +
            string.Join(",", Enumerable.Repeat(@"{""gold"":9223372036854775809,""xp"":3}", 10)) +
            @"],""mini_boss"":{""gold"":5,""xp"":7},""final_boss"":{""gold"":9,""xp"":11},
            ""first_clear"":{""gold"":13,""gems"":2},""safe"":{""gold"":1,""xp"":1},""risky"":{""gold"":1.5,""xp"":1}}";
    }
}
