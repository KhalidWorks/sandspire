using System;
using System.Collections.Generic;

namespace Sandspire.Progression
{
    public static class RiskyMinibossTowerCount
    {
        public static (int Count, bool Qualifies) Evaluate(IReadOnlyList<(string TowerId, bool Risky)> victories)
        {
            var towers = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < victories.Count; i++)
            {
                if (victories[i].Risky)
                {
                    towers.Add(victories[i].TowerId);
                }
            }

            return (towers.Count, towers.Count >= 5);
        }
    }
}
