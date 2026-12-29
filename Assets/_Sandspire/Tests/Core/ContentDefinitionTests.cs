using System;
using Attack = Sandspire.Content.BossDefinition.AttackPattern;
using NUnit.Framework;
using Sandspire.Content;
using Sandspire.Foundation;
using Modules = Sandspire.Content.EnemyDefinition.BehaviorModule;
namespace Sandspire.Tests.Core
{
    public sealed class ContentDefinitionTests
    {
        [Test]
        public void Definitions_PreserveConvertedValuesAndOwnCollections()
        {
            var towerId = new ContentId("T03");
            var enemyId = new ContentId("E07");
            var shield = new Modules.DirectionalShield("front", new[] { "above", "back" }, new[] { "turning" }, 0.375);
            var summon = new Modules.Summon(enemyId, 2.375, 2);
            var modules = new Modules[] { shield, summon };
            var enemy = new EnemyDefinition(enemyId, ("enemy_fixture", "qarin", towerId), 2, modules);
            modules[0] = summon;
            Assert.That(enemy.BehaviorModules, Is.EqualTo(new Modules[] { shield, summon }));
            Assert.That(((Modules.Summon)enemy.BehaviorModules[1]).EnemyId, Is.EqualTo(enemyId));
            var effect = new SkillDefinition.EffectValues(default, new(null, 0.4375, null, null), default, default);
            var levels = new[] { new SkillDefinition.LevelDefinition(1, "persistent", effect) };
            var skill = new SkillDefinition(new ContentId("I02"), new("skill_fixture", "ice", "rare", towerId), levels);
            levels[0] = default;
            Assert.That(skill.Levels[0].Effects.Timing.FreezeSeconds, Is.EqualTo(0.4375));
            Assert.That(skill.Levels[0].Effects.Timing.DurationSeconds, Is.EqualTo(null));
            var tiers = new[] { new BalanceSettings.ScoreTier(3, 1.625) };
            var balance = new BalanceSettings(default, default, default, new(new(0.25, 0.375, 1.75), tiers));
            tiers[0] = default;
            Assert.That(balance.Scoring.ScoreTiers[0].Multiplier, Is.EqualTo(1.625));
            CheckCampaignDefinitions(towerId, enemyId);
        }
        private static void CheckCampaignDefinitions(ContentId towerId, ContentId enemyId)
        {
            var layouts = new[] { new[] { new ContentId("E09"), enemyId }, new[] { enemyId } };
            var rooms = new[] { new ContentId("T03-05") };
            var room = new RoomTemplateDefinition(rooms[0], new(towerId, "combat", "safe", "ordinary"),
                new(2.625, "shield", new[] { enemyId, layouts[0][0] }, layouts),
                new("fixture", Array.Empty<string>(), Array.Empty<string>(), 2));
            layouts[0][0] = enemyId;
            layouts[0] = layouts[1];
            Assert.That(room.Encounter.EnemyLayouts[0], Is.EqualTo(new[] { new ContentId("E09"), enemyId }));
            var tower = new TowerDefinition(towerId, new("tower_fixture", new("M03"), new("B03")), rooms,
                Array.Empty<TowerDefinition.BranchDefinition>());
            rooms[0] = default;
            Assert.That(tower.Rooms[0], Is.EqualTo(new ContentId("T03-05")));
            var attacks = new Attack[] { new("area", 0.75, 1) };
            var boss = new BossDefinition(tower.Metadata.MiniBossId, new(towerId, "boss_fixture"), new(9, 1.625),
                new BossDefinition.PhaseDefinition[] { new(1, attacks) });
            attacks[0] = default;
            Assert.That(boss.Phases[0].AttackPatterns[0].TelegraphSeconds, Is.EqualTo(0.75));
            var rewards = new EconomyBalance.Reward[] { new(19, 1L << 40) };
            var economy = new EconomyBalance(towerId, rewards, default, default);
            rewards[0] = default;
            Assert.That(economy.OrdinaryRooms[0].Xp, Is.EqualTo(new System.Numerics.BigInteger(1L << 40)));
        }
    }
}
