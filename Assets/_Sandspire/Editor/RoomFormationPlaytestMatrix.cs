using System;
using System.Collections.Generic;

namespace Sandspire.Editor
{
    public static class RoomFormationPlaytestMatrix
    {
        public sealed class Template
        {
            public string TowerId { get; }
            public string TemplateId { get; }
            public IReadOnlyList<string> FormationIds { get; }

            public Template(string towerId, string templateId, IReadOnlyList<string> formationIds)
            {
                TowerId = towerId;
                TemplateId = templateId;
                FormationIds = formationIds;
            }
        }

        public sealed class Row
        {
            public string TowerId { get; }
            public string TemplateId { get; }
            public string FormationId { get; }

            internal Row(string towerId, string templateId, string formationId)
            {
                TowerId = towerId;
                TemplateId = templateId;
                FormationId = formationId;
            }
        }

        public static IReadOnlyList<Row> Build(IReadOnlyList<Template> templates)
        {
            var rows = new List<Row>();
            foreach (var template in templates)
            {
                if (template.FormationIds.Count == 0)
                    rows.Add(new Row(template.TowerId, template.TemplateId, null));
                else
                    foreach (var formationId in template.FormationIds)
                        rows.Add(new Row(template.TowerId, template.TemplateId, formationId));
            }
            rows.Sort(CompareRows);
            return rows.AsReadOnly();
        }

        private static int CompareRows(Row left, Row right)
        {
            int comparison = StringComparer.Ordinal.Compare(left.TowerId, right.TowerId);
            if (comparison != 0) return comparison;
            comparison = StringComparer.Ordinal.Compare(left.TemplateId, right.TemplateId);
            return comparison != 0 ? comparison : StringComparer.Ordinal.Compare(left.FormationId, right.FormationId);
        }
    }
}
