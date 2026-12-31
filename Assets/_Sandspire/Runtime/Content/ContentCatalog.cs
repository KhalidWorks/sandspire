using System;
using System.Collections.Generic;
using Sandspire.Foundation;

namespace Sandspire.Content
{
    public sealed class ContentCatalog<T>
    {
        private readonly Dictionary<string, T> _entries = new Dictionary<string, T>(StringComparer.Ordinal);

        public ContentCatalog(IEnumerable<T> entries, Func<T, ContentId> selectId)
        {
            if (entries == null)
                throw new ArgumentNullException(nameof(entries));
            if (selectId == null)
                throw new ArgumentNullException(nameof(selectId));

            foreach (T entry in entries)
            {
                ContentId id = selectId(entry);
                if (!id.IsValid)
                    throw new ArgumentException("Catalog entries require a valid content ID.", nameof(entries));
                if (!_entries.TryAdd(id.Value, entry))
                    throw new ArgumentException($"Duplicate catalog ID '{id.Value}'.", nameof(entries));
            }
        }

        public bool TryGet(ContentId id, out T value)
        {
            if (id.IsValid)
                return _entries.TryGetValue(id.Value, out value);

            value = default;
            return false;
        }
    }
}
