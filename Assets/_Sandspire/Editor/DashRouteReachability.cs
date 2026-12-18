using System;
using System.Collections.Generic;

namespace Sandspire.Editor
{
    public sealed class DashRouteReachability
    {
        public readonly struct Link
        {
            public Link(int from, int to, bool isDash, double distance = 0)
            {
                From = from;
                To = to;
                IsDash = isDash;
                Distance = distance;
            }

            public int From { get; }
            public int To { get; }
            public bool IsDash { get; }
            public double Distance { get; }
        }

        private readonly double _minimum;
        private readonly double _maximum;

        public DashRouteReachability(double minimum, double maximum)
        {
            ValidateDistance(minimum, nameof(minimum));
            ValidateDistance(maximum, nameof(maximum));
            if (minimum > maximum)
                throw new ArgumentOutOfRangeException(nameof(maximum));
            _minimum = minimum;
            _maximum = maximum;
        }

        public bool IsReachable(int start, int exit, IReadOnlyList<Link> links)
        {
            if (links == null)
                throw new ArgumentNullException(nameof(links));
            var outgoing = BuildOutgoing(links);
            var visited = new HashSet<int> { start };
            var pending = new Queue<int>();
            pending.Enqueue(start);
            while (pending.Count > 0)
            {
                int node = pending.Dequeue();
                if (node == exit)
                    return true;
                if (!outgoing.TryGetValue(node, out var next))
                    continue;
                foreach (var link in next)
                {
                    if (visited.Add(link.To))
                        pending.Enqueue(link.To);
                }
            }
            return false;
        }

        private Dictionary<int, List<Link>> BuildOutgoing(IReadOnlyList<Link> links)
        {
            var outgoing = new Dictionary<int, List<Link>>();
            foreach (var link in links)
            {
                if (link.IsDash)
                {
                    ValidateDistance(link.Distance, nameof(links));
                    if (link.Distance < _minimum || link.Distance > _maximum)
                        continue;
                }
                if (!outgoing.TryGetValue(link.From, out var next))
                {
                    next = new List<Link>();
                    outgoing.Add(link.From, next);
                }
                next.Add(link);
            }
            return outgoing;
        }

        private static void ValidateDistance(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0)
                throw new ArgumentOutOfRangeException(name);
        }
    }
}
