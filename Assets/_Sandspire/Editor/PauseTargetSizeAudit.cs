using System.Collections.Generic;

namespace Sandspire.Editor
{
    public static class PauseTargetSizeAudit
    {
        public readonly struct Layout
        {
            public Layout(string id, decimal? widthDp, decimal? heightDp)
            {
                Id = id;
                WidthDp = widthDp;
                HeightDp = heightDp;
            }

            public string Id { get; }
            public decimal? WidthDp { get; }
            public decimal? HeightDp { get; }
        }

        public static IReadOnlyList<string> FindFailingLayouts(IEnumerable<Layout> layouts)
        {
            var findings = new List<string>();
            foreach (var layout in layouts)
            {
                if (!layout.WidthDp.HasValue || !layout.HeightDp.HasValue
                    || layout.WidthDp.Value < 48m || layout.HeightDp.Value < 48m)
                {
                    findings.Add(layout.Id);
                }
            }

            return findings;
        }
    }
}
