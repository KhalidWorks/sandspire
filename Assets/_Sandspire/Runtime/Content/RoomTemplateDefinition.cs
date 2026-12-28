using System;
using System.Collections.Generic;
using System.Numerics;
using Sandspire.Foundation;

namespace Sandspire.Content
{
    public sealed class RoomTemplateDefinition
    {
        public ContentId Id { get; }
        public RoomContext Context { get; }
        public EncounterDefinition Encounter { get; }
        public LayoutDefinition Layout { get; }

        public RoomTemplateDefinition(ContentId id, RoomContext context,
            EncounterDefinition encounter, LayoutDefinition layout)
        {
            Id = id;
            Context = context;
            Encounter = encounter;
            Layout = layout;
        }

        public readonly struct RoomContext
        {
            public ContentId TowerId { get; }
            public string RoomRole { get; }
            public string BranchType { get; }
            public string RewardProfile { get; }

            public RoomContext(ContentId towerId, string roomRole, string branchType, string rewardProfile)
            {
                TowerId = towerId;
                RoomRole = roomRole;
                BranchType = branchType;
                RewardProfile = rewardProfile;
            }
        }

        public readonly struct EncounterDefinition
        {
            public double DifficultyBudget { get; }
            public string MechanicalChallenge { get; }
            public IReadOnlyList<ContentId> EnemyPool { get; }
            public IReadOnlyList<IReadOnlyList<ContentId>> EnemyLayouts { get; }

            public EncounterDefinition(double difficultyBudget, string mechanicalChallenge,
                ContentId[] enemyPool, ContentId[][] enemyLayouts)
            {
                DifficultyBudget = difficultyBudget;
                MechanicalChallenge = mechanicalChallenge;
                EnemyPool = ContentSnapshot.Copy(enemyPool);
                var formations = new IReadOnlyList<ContentId>[enemyLayouts.Length];
                for (int index = 0; index < formations.Length; index++)
                    formations[index] = ContentSnapshot.Copy(enemyLayouts[index]);
                EnemyLayouts = Array.AsReadOnly(formations);
            }
        }

        public readonly struct LayoutDefinition
        {
            public string PlatformLayout { get; }
            public IReadOnlyList<string> HazardSet { get; }
            public IReadOnlyList<string> RequiredCapabilities { get; }
            public BigInteger ValidationVersion { get; }

            public LayoutDefinition(string platformLayout, string[] hazardSet,
                string[] requiredCapabilities, BigInteger validationVersion)
            {
                PlatformLayout = platformLayout;
                HazardSet = ContentSnapshot.Copy(hazardSet);
                RequiredCapabilities = ContentSnapshot.Copy(requiredCapabilities);
                ValidationVersion = validationVersion;
            }
        }
    }

    internal static class ContentSnapshot
    {
        internal static IReadOnlyList<T> Copy<T>(T[] values)
        {
            var snapshot = new T[values.Length];
            Array.Copy(values, snapshot, values.Length);
            return Array.AsReadOnly(snapshot);
        }
    }
}
