using System;
using System.Collections.Generic;
using System.Linq;

namespace Sandspire.Editor
{
    public static class HazardCueShapeAudit
    {
        public enum CueState { IncomingAttack, ActiveAttack, SafeZone }
        public enum FindingKind { MissingShape, AmbiguousShape }

        public readonly struct Record
        {
            public Record(string towerId, CueState state, string shapeId)
            {
                TowerId = towerId;
                State = state;
                ShapeId = shapeId;
            }

            public string TowerId { get; }
            public CueState State { get; }
            public string ShapeId { get; }
        }

        public sealed class Finding
        {
            internal Finding(FindingKind kind, int index, string towerId, string shapeId,
                IReadOnlyList<CueState> states)
            {
                Kind = kind;
                Index = index;
                TowerId = towerId;
                ShapeId = shapeId;
                States = states;
            }

            public FindingKind Kind { get; }
            public int Index { get; }
            public string TowerId { get; }
            public string ShapeId { get; }
            public IReadOnlyList<CueState> States { get; }
        }

        public static IReadOnlyList<Finding> Inspect(IReadOnlyList<Record> records)
        {
            if (records == null) throw new ArgumentNullException(nameof(records));
            var findings = new List<Finding>();
            var present = new List<Record>();
            for (int i = 0; i < records.Count; i++)
            {
                var record = records[i];
                if (string.IsNullOrWhiteSpace(record.ShapeId))
                    findings.Add(new Finding(FindingKind.MissingShape, i, record.TowerId, record.ShapeId,
                        Array.AsReadOnly(new[] { record.State })));
                else
                    present.Add(record);
            }

            foreach (var tower in present.GroupBy(record => record.TowerId, StringComparer.Ordinal))
            {
                foreach (var shape in tower.GroupBy(record => record.ShapeId, StringComparer.Ordinal))
                {
                    var states = shape.Select(record => record.State).Distinct().ToArray();
                    if (states.Length > 1)
                        findings.Add(new Finding(FindingKind.AmbiguousShape, -1, tower.Key, shape.Key,
                            Array.AsReadOnly(states)));
                }
            }
            return findings.AsReadOnly();
        }
    }
}
