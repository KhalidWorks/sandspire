using System.Collections.Generic;
using NUnit.Framework;
using Sandspire.Editor;
using Audit = Sandspire.Editor.GameplayTelemetryFieldAudit;

namespace Sandspire.Tests.Editor
{
    public class GameplayTelemetryFieldAuditTests
    {
        [Test]
        public void MappedForbiddenFields_AreReportedByEventType()
        {
            var inventories = new[]
            {
                new Audit.Inventory("alpha", new[] { "contact_a", "contact_b", "place_a" }),
                new Audit.Inventory("beta", new[] { "contact_a" })
            };
            var mappings = new[]
            {
                Map("contact_a", Audit.Category.Email), Map("contact_b", Audit.Category.Phone),
                Map("place_a", Audit.Category.PreciseLocation)
            };
            var findings = Audit.Audit(inventories, mappings);
            Assert.That(findings.Count, Is.EqualTo(4));
            Check(findings[0], "alpha", "contact_a", Audit.Category.Email);
            Check(findings[1], "alpha", "contact_b", Audit.Category.Phone);
            Check(findings[2], "alpha", "place_a", Audit.Category.PreciseLocation);
            Check(findings[3], "beta", "contact_a", Audit.Category.Email);
        }

        [Test]
        public void CoarseDeviceTier_IsNotFlagged()
        {
            var inventories = new[] { new Audit.Inventory("alpha", new[] { "device_tier", "contact_a" }) };
            var findings = Audit.Audit(inventories, new[] { Map("contact_a", Audit.Category.Email) });
            Assert.That(findings.Count, Is.EqualTo(1));
            Check(findings[0], "alpha", "contact_a", Audit.Category.Email);
        }

        [Test]
        public void ExplicitAliases_AreFlaggedOnlyWhenMapped()
        {
            var inventories = new[] { new Audit.Inventory("alpha", new[] { "alias_a", "Alias_a" }) };
            var mapped = Audit.Audit(inventories, new[] { Map("alias_a", Audit.Category.Phone) });
            Assert.That(mapped.Count, Is.EqualTo(1));
            Check(mapped[0], "alpha", "alias_a", Audit.Category.Phone);
            var unmapped = Audit.Audit(inventories, new KeyValuePair<string, Audit.Category>[0]);
            Assert.That(unmapped, Is.Empty);
        }

        private static KeyValuePair<string, Audit.Category> Map(string name, Audit.Category category)
        {
            return new KeyValuePair<string, Audit.Category>(name, category);
        }

        private static void Check(Audit.Finding finding, string eventType, string field, Audit.Category category)
        {
            Assert.That(finding.EventType, Is.EqualTo(eventType));
            Assert.That(finding.FieldName, Is.EqualTo(field));
            Assert.That(finding.MappedCategory, Is.EqualTo(category));
        }
    }
}
