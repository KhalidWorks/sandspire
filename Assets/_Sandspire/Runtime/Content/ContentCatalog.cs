using System;
using System.Collections.Generic;
using Sandspire.Foundation;

namespace Sandspire.Content
{
    public sealed class ContentCatalog<T>
    {
        private readonly ContentId[] _ids;
        private readonly T[] _entries;

        // Generated callers supply entries in strictly increasing ordinal ID order.
        public ContentCatalog(IEnumerable<T> entries, Func<T, ContentId> selectId)
        {
            if (entries == null)
                throw new ArgumentNullException(nameof(entries));
            if (selectId == null)
                throw new ArgumentNullException(nameof(selectId));

            var ids = new List<ContentId>();
            var values = new List<T>();
            ContentId previousId = default;
            foreach (T entry in entries)
            {
                ContentId id = selectId(entry);
                if (!id.IsValid)
                    throw new ArgumentException("Catalog entries require a valid content ID.", nameof(entries));
                if (previousId.CompareTo(id) >= 0)
                    throw new ArgumentException("Catalog IDs must be unique and in ordinal order.", nameof(entries));

                ids.Add(id);
                values.Add(entry);
                previousId = id;
            }

            _ids = ids.ToArray();
            _entries = values.ToArray();
        }

        public bool TryGet(ContentId id, out T value)
        {
            int index = id.IsValid ? Array.BinarySearch(_ids, id) : -1;
            if (index >= 0)
            {
                value = _entries[index];
                return true;
            }

            value = default;
            return false;
        }
    }
}
