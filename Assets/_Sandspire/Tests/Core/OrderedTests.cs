using System;
using System.Collections.Generic;
using NUnit.Framework;
using Sandspire.Foundation;

namespace Sandspire.Tests.Core
{
    public sealed class OrderedTests
    {
        private static readonly ContentId A = new ContentId("A");
        private static readonly ContentId B = new ContentId("B");
        private static readonly ContentId Long = new ContentId("AA");
        private static readonly IComparer<ContentId> Total = Comparer<ContentId>.Create((x, y) =>
            x.Value.Length != y.Value.Length ? x.Value.Length.CompareTo(y.Value.Length) : x.CompareTo(y));
        private static readonly IComparer<ContentId> Primary = Comparer<ContentId>.Create((x, y) =>
            x.Value.Length.CompareTo(y.Value.Length));

        [TestCase(false)]
        [TestCase(true)]
        public void CopyKeys_OrdersBothSourcesAndPreservesTail(bool set)
        {
            var dictionary = new Dictionary<ContentId, int> { [Long] = 1, [B] = 2, [A] = 3 };
            var hashSet = new HashSet<ContentId> { A, B, Long };
            ICollection<ContentId> keys = set ? (ICollection<ContentId>)hashSet : dictionary.Keys;
            var output = new[] { Long, Long, Long, B };
            Assert.That(Ordered.CopyKeys(keys, output, Total), Is.EqualTo(3));
            Assert.That(output, Is.EqualTo(new[] { A, B, Long, B }));
            Assert.That(keys.Count, Is.EqualTo(3));
            Assert.That(keys.Contains(A) && keys.Contains(B) && keys.Contains(Long), Is.True);
            var exact = new ContentId[3];
            Assert.That(Ordered.CopyKeys(keys, exact, Total), Is.EqualTo(3));
            Assert.That(exact, Is.EqualTo(new[] { A, B, Long }));
            keys = set ? (ICollection<ContentId>)new HashSet<ContentId>() : new Dictionary<ContentId, int>().Keys;
            Assert.That(Ordered.CopyKeys(keys, Array.Empty<ContentId>(), Total), Is.Zero);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CopyKeys_RejectsUnresolvedTies(bool set)
        {
            ICollection<ContentId> keys = set ? (ICollection<ContentId>)new HashSet<ContentId> { A, B }
                : new Dictionary<ContentId, int> { [A] = 1, [B] = 2 }.Keys;
            Assert.Throws<ArgumentException>(() => Ordered.CopyKeys(keys, new ContentId[2], Primary));
        }

        [Test]
        public void CopyKeys_RejectsShortBufferBeforeWriting()
        {
            var keys = new HashSet<ContentId> { A, B };
            var output = new[] { Long };
            Assert.Throws<ArgumentException>(() => Ordered.CopyKeys(keys, output, Total));
            Assert.That(output, Is.EqualTo(new[] { Long }));
            Assert.Throws<ArgumentNullException>(() => Ordered.CopyKeys<ContentId>(null, output, Total));
            Assert.Throws<ArgumentNullException>(() => Ordered.CopyKeys(keys, null, Total));
            Assert.Throws<ArgumentNullException>(() => Ordered.CopyKeys(keys, output, null));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CopyKeys_WarmedCallsAllocateZeroBytes(bool set)
        {
            var dictionary = new Dictionary<ContentId, int>();
            var hashSet = new HashSet<ContentId>();
            for (int i = 0; i < 32; i++)
            {
                var key = new ContentId("A" + i);
                dictionary.Add(key, i);
                hashSet.Add(key);
            }
            ICollection<ContentId> keys = set ? (ICollection<ContentId>)hashSet : dictionary.Keys;
            var output = new ContentId[32];
            for (int i = 0; i < 100; i++) Ordered.CopyKeys(keys, output, Total);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) Ordered.CopyKeys(keys, output, Total);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(allocated, Is.Zero);
        }
    }
}
