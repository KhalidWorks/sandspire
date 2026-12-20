using System.Collections.Generic;

namespace Sandspire.Editor
{
    public static class MasteryOpportunityAudit
    {
        public readonly struct Route
        {
            public Route(string towerId, string routeId, int? count)
            {
                TowerId = towerId;
                RouteId = routeId;
                Count = count;
            }

            public string TowerId { get; }
            public string RouteId { get; }
            public int? Count { get; }
        }

        public enum FindingKind { MissingCount, InsufficientCount }

        public readonly struct Finding
        {
            public Finding(Route route, int minimum, FindingKind kind)
            {
                TowerId = route.TowerId;
                RouteId = route.RouteId;
                RequiredMinimum = minimum;
                SuppliedCount = route.Count;
                Kind = kind;
            }

            public string TowerId { get; }
            public string RouteId { get; }
            public int RequiredMinimum { get; }
            public int? SuppliedCount { get; }
            public FindingKind Kind { get; }
        }

        public static IReadOnlyList<Finding> Evaluate(IReadOnlyList<Route> routes)
        {
            var findings = new List<Finding>();
            foreach (var route in routes)
            {
                int minimum = Minimum(route.TowerId);
                if (minimum == 0) continue;
                if (!route.Count.HasValue)
                    findings.Add(new Finding(route, minimum, FindingKind.MissingCount));
                else if (route.Count.Value < minimum)
                    findings.Add(new Finding(route, minimum, FindingKind.InsufficientCount));
            }
            return findings;
        }

        private static int Minimum(string towerId)
        {
            switch (towerId)
            {
                case "T03": return 6;
                case "T04": return 3;
                case "T06": return 4;
                case "T08": return 5;
                default: return 0;
            }
        }
    }
}
