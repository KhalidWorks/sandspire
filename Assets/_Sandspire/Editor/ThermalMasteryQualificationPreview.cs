using System.Collections.Generic;
using Sandspire.Foundation;
using Sandspire.Progression;
namespace Sandspire.Editor
{
    public static class ThermalMasteryQualificationPreview
    {
        public readonly struct RoomFact
        {
            public readonly RoomInstanceId Id;
            public readonly bool Completed, HasThermalHazard;
            public readonly int EnvironmentalDamage;
            public RoomFact(RoomInstanceId id, bool completed, bool hasThermalHazard, int environmentalDamage)
            { Id = id; Completed = completed;
                HasThermalHazard = hasThermalHazard; EnvironmentalDamage = environmentalDamage;
            }
        }
        public static (int count, bool eligible) Evaluate(IReadOnlyList<RoomFact> rooms, bool won, bool revive)
        {
            var facts = new ThermalMasteryQualification.RoomFact[rooms.Count];
            for (int i = 0; i < rooms.Count; i++)
                facts[i] = new ThermalMasteryQualification.RoomFact(
                    rooms[i].Id, rooms[i].Completed, rooms[i].HasThermalHazard, rooms[i].EnvironmentalDamage);
            var decision = ThermalMasteryQualification.Evaluate(facts, won, revive);
            return (decision.QualifyingRoomCount, decision.Eligible);
        }
    }
}
