using System;
using NUnit.Framework;
using UnityEngine;
using Audit = Sandspire.Editor.TextureCompressionAudit;

namespace Sandspire.Tests.Editor
{
    public sealed class TextureCompressionAuditTests
    {
        [TestCase(TextureFormat.ASTC_4x4)]
        [TestCase(TextureFormat.ASTC_5x5)]
        [TestCase(TextureFormat.ASTC_6x6)]
        [TestCase(TextureFormat.ASTC_8x8)]
        [TestCase(TextureFormat.ASTC_10x10)]
        [TestCase(TextureFormat.ASTC_12x12)]
        [TestCase(TextureFormat.ASTC_HDR_4x4)]
        [TestCase(TextureFormat.ASTC_HDR_5x5)]
        [TestCase(TextureFormat.ASTC_HDR_6x6)]
        [TestCase(TextureFormat.ASTC_HDR_8x8)]
        [TestCase(TextureFormat.ASTC_HDR_10x10)]
        [TestCase(TextureFormat.ASTC_HDR_12x12)]
        public void AstcVariants_ProduceNoFindings(TextureFormat format)
        {
            Assert.That(Audit.Audit(new[] { new Audit.Row("asset", format) }), Is.Empty);
        }

        [TestCase(TextureFormat.ETC2_RGBA8)]
        [TestCase(TextureFormat.RGBA32)]
        public void NonAstcFormats_ReportAssetIdAndFormat(TextureFormat format)
        {
            var findings = Audit.Audit(new[] { new Audit.Row("  asset ID  ", format) });
            Assert.That(findings.Count, Is.EqualTo(1));
            Assert.That(findings[0].AssetId, Is.EqualTo("  asset ID  "));
            Assert.That(findings[0].Format, Is.EqualTo(format));
            Assert.That(findings[0].Reason, Is.EqualTo(Audit.FindingReason.NonAstc));
        }

        [Test]
        public void MissingMeasurements_ReportUnmeasuredAssetIds()
        {
            var findings = Audit.Audit(new[] { new Audit.Row("first", null), new Audit.Row("second", null) });
            Assert.That(findings.Count, Is.EqualTo(2));
            Assert.That(findings[0].AssetId, Is.EqualTo("first"));
            Assert.That(findings[1].AssetId, Is.EqualTo("second"));
            foreach (var finding in findings)
            {
                Assert.That(finding.Format, Is.Null);
                Assert.That(finding.Reason, Is.EqualTo(Audit.FindingReason.Unmeasured));
            }
        }

        [Test]
        public void MixedReport_PreservesFindingOrderAndInputs()
        {
            var rows = new[] { new Audit.Row("astc", TextureFormat.ASTC_4x4),
                new Audit.Row("raw", TextureFormat.RGBA32), new Audit.Row("missing", null),
                new Audit.Row("hdr", TextureFormat.ASTC_HDR_12x12) };
            var findings = Audit.Audit(rows);
            Assert.That(findings.Count, Is.EqualTo(2));
            Assert.That(findings[0].AssetId, Is.EqualTo("raw"));
            Assert.That(findings[0].Format, Is.EqualTo(TextureFormat.RGBA32));
            Assert.That(findings[0].Reason, Is.EqualTo(Audit.FindingReason.NonAstc));
            Assert.That(findings[1].AssetId, Is.EqualTo("missing"));
            Assert.That(findings[1].Format, Is.Null);
            Assert.That(findings[1].Reason, Is.EqualTo(Audit.FindingReason.Unmeasured));
            Assert.That(rows[0].AssetId, Is.EqualTo("astc"));
            Assert.That(rows[0].Format, Is.EqualTo(TextureFormat.ASTC_4x4));
            Assert.That(rows[1].AssetId, Is.EqualTo("raw"));
            Assert.That(rows[1].Format, Is.EqualTo(TextureFormat.RGBA32));
            Assert.That(rows[2].AssetId, Is.EqualTo("missing"));
            Assert.That(rows[2].Format, Is.Null);
            Assert.That(rows[3].AssetId, Is.EqualTo("hdr"));
            Assert.That(rows[3].Format, Is.EqualTo(TextureFormat.ASTC_HDR_12x12));
        }

        [Test]
        public void EmptyReport_ProducesNoFindings()
        {
            Assert.That(Audit.Audit(Array.Empty<Audit.Row>()), Is.Empty);
        }

        [Test]
        public void InvalidInput_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentNullException>(() => Audit.Audit(null));
            Assert.Throws<ArgumentException>(() => Audit.Audit(new[] { new Audit.Row(" \t", null) }));
            Assert.Throws<ArgumentException>(() => Audit.Audit(new[] { new Audit.Row(null, null) }));
        }
    }
}
