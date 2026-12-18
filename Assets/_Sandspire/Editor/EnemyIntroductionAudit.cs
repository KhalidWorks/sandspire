using System;
using System.Collections.Generic;
using Sandspire.Foundation;

namespace Sandspire.Editor
{
    public static class EnemyIntroductionAudit
    {
        public enum Range { Below, Within, Above }

        public readonly struct Result
        {
            public int Count { get; }
            public Range Classification { get; }

            public Result(int count)
            {
                Count = count;
                Classification = count == 0 ? Range.Below : count <= 2 ? Range.Within : Range.Above;
            }
        }

        public static Result[] Audit(IReadOnlyList<IReadOnlyList<ContentId>> route)
        {
            if (route == null) throw new ArgumentNullException(nameof(route));
            var seen = new HashSet<ContentId>();
            var results = new Result[route.Count];
            for (int i = 0; i < route.Count; i++)
            {
                var room = route[i];
                if (room == null) throw new ArgumentException("Room cannot be null.", nameof(route));
                int count = 0;
                for (int j = 0; j < room.Count; j++)
                {
                    ContentId id = room[j];
                    if (!id.IsValid) throw new ArgumentException("Invalid content ID.", nameof(route));
                    if (seen.Add(id)) count++;
                }
                results[i] = new Result(count);
            }
            return results;
        }
    }
}
