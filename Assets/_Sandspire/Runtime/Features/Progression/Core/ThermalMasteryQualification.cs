using System.Collections.Generic;
using Sandspire.Foundation;

namespace Sandspire.Progression
{
    public static class ThermalMasteryQualification
    {
        public readonly struct RoomFact
        {
            public RoomInstanceId Id { get; }
            public bool Completed { get; }
            public bool HasThermalHazard { get; }
            public int EnvironmentalDamage { get; }

            public RoomFact(RoomInstanceId id, bool completed, bool hasThermalHazard, int environmentalDamage)
            {
                Id = id;
                Completed = completed;
                HasThermalHazard = hasThermalHazard;
                EnvironmentalDamage = environmentalDamage;
            }
        }

        public readonly struct Decision
        {
            public int QualifyingRoomCount { get; }
            public bool Eligible { get; }

            public Decision(int qualifyingRoomCount, bool eligible)
            {
                QualifyingRoomCount = qualifyingRoomCount;
                Eligible = eligible;
            }
        }

        public static Decision Evaluate(IReadOnlyList<RoomFact> rooms, bool won, bool rewardedRevive)
        {
            var qualifying = new SortedSet<RoomInstanceId>();
            for (int i = 0; i < rooms.Count; i++)
            {
                RoomFact room = rooms[i];
                if (room.Completed && room.HasThermalHazard && room.EnvironmentalDamage == 0)
                    qualifying.Add(room.Id);
            }

            int count = qualifying.Count;
            return new Decision(count, won && !rewardedRevive && count >= 3);
        }
    }
}
