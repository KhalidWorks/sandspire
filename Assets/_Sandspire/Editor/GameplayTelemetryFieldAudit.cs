using System;
using System.Collections.Generic;

namespace Sandspire.Editor
{
    public static class GameplayTelemetryFieldAudit
    {
        public enum Category { Email, Phone, PreciseLocation }

        public sealed class Inventory
        {
            public string EventType { get; }
            public IReadOnlyList<string> FieldNames { get; }

            public Inventory(string eventType, IReadOnlyList<string> fieldNames)
            {
                EventType = eventType;
                FieldNames = fieldNames;
            }
        }

        public sealed class Finding
        {
            public string EventType { get; }
            public string FieldName { get; }
            public Category MappedCategory { get; }

            public Finding(string eventType, string fieldName, Category category)
            {
                EventType = eventType;
                FieldName = fieldName;
                MappedCategory = category;
            }
        }

        public static IReadOnlyList<Finding> Audit(
            IReadOnlyList<Inventory> inventories, IReadOnlyList<KeyValuePair<string, Category>> mappings)
        {
            var lookup = new Dictionary<string, Category>(StringComparer.Ordinal);
            foreach (var mapping in mappings)
                lookup.Add(mapping.Key, mapping.Value);

            var findings = new List<Finding>();
            foreach (var inventory in inventories)
            {
                foreach (var field in inventory.FieldNames)
                {
                    if (lookup.TryGetValue(field, out var category))
                        findings.Add(new Finding(inventory.EventType, field, category));
                }
            }
            return findings;
        }
    }
}
