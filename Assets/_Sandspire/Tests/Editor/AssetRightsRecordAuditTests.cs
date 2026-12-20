using NUnit.Framework;
using Audit = Sandspire.Editor.AssetRightsRecordAudit;

namespace Sandspire.Tests.Editor
{
    public sealed class AssetRightsRecordAuditTests
    {
        private static Audit.Record Complete(string id = "A") => new Audit.Record
        {
            AssetId = id, ToolName = "tool", GenerationDate = "date", PlanAtGeneration = "plan",
            SourceReference = "source", ReferenceLicense = "reference", OutputLicense = "output",
            AttributionRequired = true, CommunityPublished = true, LicenseEvidence = "evidence",
            CommercialApproval = true
        };

        [Test]
        public void CompleteRecord_ReportsNoFindings()
        {
            Assert.That(Audit.Audit(new[] { Complete() }), Is.Empty);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" \t")]
        public void MissingRequiredValue_ReportsFieldAndRecord(string blank)
        {
            var a = Complete("first");
            var b = Complete("second");
            var c = Complete();
            a.ToolName = blank; a.GenerationDate = blank; a.PlanAtGeneration = blank;
            a.SourceReference = blank; a.ReferenceLicense = blank; a.OutputLicense = blank;
            a.LicenseEvidence = blank; a.AttributionRequired = null; a.CommunityPublished = null;
            a.CommercialApproval = null;
            b.LicenseEvidence = blank;
            c.AssetId = blank;
            var findings = Audit.Audit(new[] { Complete("ok"), a, b, c });
            Assert.That(findings.Count, Is.EqualTo(3));
            Assert.That(findings[0].AssetId, Is.EqualTo("first"));
            Assert.That(findings[0].RecordIndex, Is.EqualTo(1));
            Assert.That(findings[0].MissingFields, Is.EqualTo(new[] {
                "tool_name", "generation_date", "plan_at_generation", "source_reference",
                "reference_license", "output_license", "attribution_required", "community_published",
                "license_evidence", "commercial_approval" }));
            Assert.That(findings[1].AssetId, Is.EqualTo("second"));
            Assert.That(findings[1].MissingFields, Is.EqualTo(new[] { "license_evidence" }));
            Assert.That(findings[2].RecordIndex, Is.EqualTo(3));
            Assert.That(findings[2].MissingFields, Is.EqualTo(new[] { "asset_id" }));
        }

        [Test]
        public void FalseBooleans_ArePresent()
        {
            var record = Complete();
            record.AttributionRequired = false; record.CommunityPublished = false; record.CommercialApproval = false;
            var finding = Audit.Audit(new[] { record })[0];
            Assert.That(finding.MissingFields, Is.Empty);
            Assert.That(finding.ApprovalPending, Is.True);
        }

        [TestCase(false)]
        [TestCase(null)]
        public void UnapprovedRecord_ReportsPendingApproval(bool? approval)
        {
            var record = Complete();
            record.CommercialApproval = approval;
            var finding = Audit.Audit(new[] { record })[0];
            Assert.That(finding.ApprovalPending, Is.True);
            Assert.That(finding.MissingFields, Is.EqualTo(approval.HasValue
                ? new string[0] : new[] { "commercial_approval" }));
        }
    }
}
