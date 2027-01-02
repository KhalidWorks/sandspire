using System;
using System.Globalization;
using System.IO;
using NUnit.Framework;
using Sandspire.Content;
using Sandspire.Contracts;
using Sandspire.Editor.Generators;
using Sandspire.Foundation;
namespace Sandspire.Tests.Editor
{
    public sealed class ContentCatalogGeneratorTests
    {
        private const string Fixture = @"{
 ""balance_version"":1,""feel"":{""camera_hero_height_fractions"":[0.15,0.12],""default_camera_index"":1,
 ""aim_time_scales"":[0.6,0.35,0.5],""default_aim_index"":2,
 ""training_hit_stop_options"":[{""normal_ms"":52,""killing_ms"":89},{""normal_ms"":71,""killing_ms"":99},
 {""normal_ms"":51,""killing_ms"":92},{""normal_ms"":83,""killing_ms"":98}],""default_hit_stop_index"":3,
 ""charge_modes"":[""unlimited"",""charged""],""default_charge_mode_index"":1},
 ""walk_band_fraction"":0.31,""walk_hold_seconds"":0.24,""dash_min_swipe_fraction"":0.03,
 ""dash_max_swipe_fraction"":0.47,""stuck_threshold_seconds"":4,""dash_min_distance"":2,""dash_max_distance"":8,
 ""dash_speed"":25,""initial_charges"":1,""maximum_charges"":3,""recharge_interval"":1.45,""kill_refund"":2,
 ""gravity"":31,""maximum_fall_speed"":17,""wall_hold_duration"":1.1,
 ""wall_slide_speed"":3,""aim_time_scale"":0.55,""aim_budget"":4,""aim_refill_amount"":2,""aim_refill_interval"":5,
 ""initial_hearts"":2,""maximum_hearts"":5,""hit_stop_ms"":63,""killing_hit_stop_ms"":96,
 ""post_hit_invulnerability"":0.9,""player_hit_radius"":0.46,""sword_hit_reach"":0.36,""enemy_hit_damage"":2,
 ""projectile_damage"":3,""trap_damage"":4,""boss_heavy_damage"":5,""pit_damage"":6,""shield_recoil_distance"":5,
 ""walking_speed"":4.75,""walking_acceleration"":34,""walking_deceleration"":45,""aim_start_screen_fraction"":0.05,
 ""aim_assist_angle"":11,""aim_assist_range"":8,""chain_reaim_window"":0.4,""chain_air_hold"":0.5,
 ""aim_assist_dwell_steps"":3,
 ""chain_kill_interval"":1.6,""score_tiers"":[{""minimum_kills"":2,""multiplier"":1.1},
 {""minimum_kills"":4,""multiplier"":1.6},{""minimum_kills"":6,""multiplier"":2.1},
 {""minimum_kills"":9,""multiplier"":3.1},{""minimum_kills"":13,""multiplier"":4.1}],
 ""direct_skill_multiplier_cap"":2.9,""indirect_damage_ratio_cap"":0.4,""barrier_cap"":0,""freeze_cap"":0.7,
 ""burn_stack_cap"":2,""chill_stack_cap"":1,""electric_stack_cap"":1}";
        [Test, SetCulture("fr-FR")]
        public void Generate_EmitsLoadedBalanceValues()
        {
            string rendered = ContentCatalogGenerator.RenderBalance(Fixture, "fixture");
            Assert.That(rendered, Does.Contain("DashCharges(1, 3, 1.45d, 2)"));
            Assert.That(rendered, Does.Contain("WalkingMotion(4.75d, 34d, 45d)").And.Contain("(0.31d, 0.24d)"));
            Assert.That(rendered, Does.Contain("{ 0.15d, 0.12d }, 1").And.Contain("{ 0.6d, 0.35d, 0.5d }, 2"));
            Assert.That(rendered, Does.Contain("{ (52, 89), (71, 99), (51, 92), (83, 98) }, 3"));
            Assert.That(rendered, Does.Contain("ChargeMode.Unlimited, TrainingFeelSettings.ChargeMode.Charged }, 1"));
            Assert.That(rendered, Does.Contain("AimAssistSettings(0.05d, 11d, 8d, 3)"));
            string path = Path.Combine(FoundationGenerator.ProjectRoot, ContentCatalogGenerator.BalanceSource);
            var read = new ContentLoader().Load<BalanceSettings>(new ContentLoadRequest(File.ReadAllText(path), path));
            Assert.That(read.TryGetValue(out var balance), Is.True, read.Message);
            Assert.That(RuntimeContentCatalog.Balance.BalanceVersion, Is.EqualTo(balance.BalanceVersion));
            Assert.That(RuntimeContentCatalog.Movement, Is.EqualTo(balance.Movement));
            Assert.That(RuntimeContentCatalog.Balance.Combat, Is.EqualTo(balance.Combat));
            Assert.That(RuntimeContentCatalog.Balance.Skills, Is.EqualTo(balance.Skills));
            Assert.That(RuntimeContentCatalog.Balance.Scoring.Chain, Is.EqualTo(balance.Scoring.Chain));
            Assert.That(RuntimeContentCatalog.Balance.Scoring.ScoreTiers, Is.EqualTo(balance.Scoring.ScoreTiers));
            var feel = RuntimeContentCatalog.Feel;
            var expected = balance.Feel;
            Assert.That(feel.CameraHeroHeightFractions, Is.EqualTo(expected.CameraHeroHeightFractions));
            Assert.That(feel.AimTimeScales, Is.EqualTo(expected.AimTimeScales));
            Assert.That(feel.TrainingHitStopOptions, Is.EqualTo(expected.TrainingHitStopOptions));
            Assert.That(feel.ChargeModes, Is.EqualTo(expected.ChargeModes));
            Assert.That((feel.DefaultCameraIndex, feel.DefaultAimIndex,
                feel.DefaultHitStopIndex, feel.DefaultChargeModeIndex),
                Is.EqualTo((expected.DefaultCameraIndex, expected.DefaultAimIndex, expected.DefaultHitStopIndex,
                    expected.DefaultChargeModeIndex)));
        }
        [Test]
        public void GenerateAt_IsByteStableAndPreservesMetadata()
        {
            var directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
            try
            {
                string root = directory.FullName;
                string source = Path.Combine(root, ContentCatalogGenerator.BalanceSource);
                string output = Path.Combine(root, ContentCatalogGenerator.CatalogOutput);
                string meta = output + ".meta";
                Directory.CreateDirectory(Path.GetDirectoryName(source));
                File.WriteAllText(source, Fixture);
                ContentCatalogGenerator.GenerateAt(root);
                byte[] first = File.ReadAllBytes(output);
                Assert.That(first, Is.EqualTo(System.Text.Encoding.UTF8.GetBytes(
                    ContentCatalogGenerator.RenderBalance(Fixture, source))));

                const string companion = "fileFormatVersion: 2\nguid: 1f46eb4ce5bb44dabdd85181c5aa534c\n";
                File.WriteAllText(meta, companion);
                byte[] metadata = File.ReadAllBytes(meta);
                string changed = Fixture.Replace(@"""dash_speed"":25", @"""dash_speed"":27");
                File.WriteAllText(source, changed);
                ContentCatalogGenerator.GenerateAt(root);
                byte[] updated = File.ReadAllBytes(output);
                Assert.That(updated, Is.Not.EqualTo(first));
                Assert.That(updated, Is.EqualTo(System.Text.Encoding.UTF8.GetBytes(
                    ContentCatalogGenerator.RenderBalance(changed, source))));
                File.SetLastWriteTimeUtc(output, new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc));
                DateTime timestamp = File.GetLastWriteTimeUtc(output);

                ContentCatalogGenerator.GenerateAt(root);
                Assert.That(File.ReadAllBytes(output), Is.EqualTo(updated));
                Assert.That(File.GetLastWriteTimeUtc(output), Is.EqualTo(timestamp));
                Assert.That(File.ReadAllBytes(meta), Is.EqualTo(metadata));
                Assert.That(System.Linq.Enumerable.Select(Directory.GetFiles(Path.GetDirectoryName(output)),
                    Path.GetFileName), Is.EquivalentTo(new[] { Path.GetFileName(output), Path.GetFileName(meta) }));
            }
            finally { directory.Delete(true); }
        }

        [TestCase("{@", "$", "Malformed JSON")]
        [TestCase(@"{""balance_version"":2}", "balance_version", "Unsupported balance version")]
        [TestCase(Fixture, "feel.default_charge_mode_index", "Use a whole number")]
        public void Generate_RejectsInvalidInputBeforeWrite(string input, string field, string diagnostic)
        {
            var directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
            try
            {
                string source = Path.Combine(directory.FullName, ContentCatalogGenerator.BalanceSource);
                string output = Path.Combine(directory.FullName, ContentCatalogGenerator.CatalogOutput);
                Directory.CreateDirectory(Path.GetDirectoryName(source));
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                byte[] original = { 0xEF, 0xBB, 0xBF, 13, 10 };
                File.WriteAllBytes(output, original);
                File.WriteAllText(source, input.Replace(@"index"":1}", @"index"":4}"));
                var failure = Assert.Throws<FormatException>(() =>
                    ContentCatalogGenerator.GenerateAt(directory.FullName));
                Assert.That(failure.Message, Does.Contain(source).And.Contain(field).And.Contain(diagnostic));
                Assert.That(File.ReadAllBytes(output), Is.EqualTo(original));
            }
            finally { directory.Delete(true); }
        }
        [Test]
        public void Generate_OrdersIdsAndRejectsDuplicates()
        {
            var (first, second) = ((Id: new ContentId("E10"), Payload: 10), (Id: new ContentId("E2"), Payload: 2));
            string ordered = ContentCatalogGenerator.RenderIdRegistrations(new[] { second, first }, item => item.Id);
            Assert.That(ContentCatalogGenerator.RenderIdRegistrations(new[] { first, second }, item => item.Id),
                Is.EqualTo(ordered));
            Assert.That(ordered, Is.EqualTo("                new ContentId(\"E10\"),\n" +
                "                new ContentId(\"E2\"),\n"));
            var index = new ContentCatalog<(ContentId Id, int Payload)>(new[] { second, first }, item => item.Id);
            Assert.That(index.TryGet(first.Id, out var found) && found.Equals(first), Is.True);
            Assert.That(index.TryGet(new ContentId("E3"), out _), Is.False);
            Assert.Throws<ArgumentException>(() =>
                ContentCatalogGenerator.RenderIdRegistrations(new[] { first, first }, item => item.Id));
            Assert.Throws<ArgumentException>(() =>
                ContentCatalogGenerator.RenderIdRegistrations(new ContentId[1], id => id));
        }
    }
}
