using System.Collections.Generic;

namespace Sandspire.Editor
{
    public static class AssetRightsRecordAudit
    {
        public sealed class Record
        {
            public string AssetId { get; set; }
            public string ToolName { get; set; }
            public string GenerationDate { get; set; }
            public string PlanAtGeneration { get; set; }
            public string SourceReference { get; set; }
            public string ReferenceLicense { get; set; }
            public string OutputLicense { get; set; }
            public bool? AttributionRequired { get; set; }
            public bool? CommunityPublished { get; set; }
            public string LicenseEvidence { get; set; }
            public bool? CommercialApproval { get; set; }
        }

        public sealed class Finding
        {
            public string AssetId { get; internal set; }
            public int RecordIndex { get; internal set; }
            public IReadOnlyList<string> MissingFields { get; internal set; }
            public bool ApprovalPending { get; internal set; }
        }

        public static IReadOnlyList<Finding> Audit(IReadOnlyList<Record> records)
        {
            var findings = new List<Finding>();
            for (int i = 0; i < records.Count; i++)
            {
                Record record = records[i];
                var missing = MissingFields(record);
                bool pending = record.CommercialApproval != true;
                if (missing.Count > 0 || pending)
                    findings.Add(new Finding { AssetId = record.AssetId, RecordIndex = i,
                        MissingFields = missing.AsReadOnly(), ApprovalPending = pending });
            }
            return findings.AsReadOnly();
        }

        private static List<string> MissingFields(Record record)
        {
            var missing = new List<string>();
            AddMissing(missing, "asset_id", record.AssetId);
            AddMissing(missing, "tool_name", record.ToolName);
            AddMissing(missing, "generation_date", record.GenerationDate);
            AddMissing(missing, "plan_at_generation", record.PlanAtGeneration);
            AddMissing(missing, "source_reference", record.SourceReference);
            AddMissing(missing, "reference_license", record.ReferenceLicense);
            AddMissing(missing, "output_license", record.OutputLicense);
            if (!record.AttributionRequired.HasValue) missing.Add("attribution_required");
            if (!record.CommunityPublished.HasValue) missing.Add("community_published");
            AddMissing(missing, "license_evidence", record.LicenseEvidence);
            if (!record.CommercialApproval.HasValue) missing.Add("commercial_approval");
            return missing;
        }

        private static void AddMissing(List<string> missing, string field, string value)
        {
            if (string.IsNullOrWhiteSpace(value)) missing.Add(field);
        }
    }
}
