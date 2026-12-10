using System;
using System.Globalization;
using NUnit.Framework;
using Sandspire.Foundation;

namespace Sandspire.Tests.Core
{
    public sealed class IdentifierTests
    {
        private static RoomInstanceId Room(string run, int index) => new RoomInstanceId(new RunId(run), index);
        private static (RoomInstanceId Room, string Token) Attempt(string run, int index, string token)
            => (Room(run, index), token);

        [Test]
        public void ContentId_AcceptsCanonicalTokensAndRejectsMalformedTokens()
        {
            foreach (string token in new[] { "E01", "ARM00", "T01-01", "A", "ABC123-9" })
                Assert.That(new ContentId(token).Value, Is.EqualTo(token));
            foreach (string token in new[] { null, "", "e01", "É01", " E01", "E01 ", "1A", "A-", "A--1", "A-1A" })
                Assert.Throws<ArgumentException>(() => new ContentId(token));
        }

        [Test]
        public void Identifiers_RejectDefaultsAndInvalidComponents()
        {
            Defaults(default(ContentId), new ContentId("A"), default(ContentId).IsValid);
            Defaults(default(RunId), new RunId("a"), default(RunId).IsValid);
            Defaults(default(TransactionId), new TransactionId("a"), default(TransactionId).IsValid);
            Defaults(default(RoomInstanceId), Room("a", 1), default(RoomInstanceId).IsValid);
            Defaults(default(EntityId), new EntityId(Attempt("a", 1, "x"), 0), default(EntityId).IsValid);
            Defaults(default(DashId), new DashId(Attempt("a", 1, "x"), 0), default(DashId).IsValid);
            Defaults(default(EventId), new EventId(Attempt("a", 1, "x"), 0, 0), default(EventId).IsValid);
            foreach (string token in new[] { null, "", " \t" })
            {
                Assert.Throws<ArgumentException>(() => new RunId(token));
                Assert.Throws<ArgumentException>(() => new TransactionId(token));
                Assert.Throws<ArgumentException>(() => new EntityId((Room("a", 1), token), 0));
                Assert.Throws<ArgumentException>(() => new DashId((Room("a", 1), token), 0));
                Assert.Throws<ArgumentException>(() => new EventId((Room("a", 1), token), 0, 0));
            }
            Assert.That(new ContentId("A").IsValid, Is.True);
            Assert.That(new RunId("a").IsValid, Is.True);
            Assert.That(new TransactionId("a").IsValid, Is.True);
            Assert.That(Room("a", 1).IsValid, Is.True);
            Assert.That(new EntityId(Attempt("a", 1, "x"), 0).IsValid, Is.True);
            Assert.That(new DashId(Attempt("a", 1, "x"), 0).IsValid, Is.True);
            Assert.That(new EventId(Attempt("a", 1, "x"), 0, 0).IsValid, Is.True);
            Assert.That(new RunId(" x: ").Value, Is.EqualTo(" x: "));
            Assert.That(new TransactionId(" x: ").Value, Is.EqualTo(" x: "));
            Assert.Throws<ArgumentException>(() => new RoomInstanceId(default, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Room("a", 0));
            Assert.Throws<ArgumentException>(() => new EntityId((default, "x"), 0));
            Assert.Throws<ArgumentException>(() => new DashId((default, "x"), 0));
            Assert.Throws<ArgumentException>(() => new EventId((default, "x"), 0, 0));
            var attempt = Attempt("a", 1, "x");
            Assert.Throws<ArgumentOutOfRangeException>(() => new EntityId(attempt, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new DashId(attempt, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new EventId(attempt, -1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new EventId(attempt, 0, -1));
        }

        private static void Defaults<T>(T empty, T valid, bool isValid) where T : IComparable<T>, IEquatable<T>
        {
            Assert.That(isValid, Is.False);
            Assert.That(empty.Equals(default(T)), Is.True);
            Assert.That(empty.CompareTo(default), Is.EqualTo(0));
            Assert.That(empty.CompareTo(valid), Is.LessThan(0));
        }

        [Test]
        public void Identifiers_EqualityAndHashAgree()
        {
            Equal(new ContentId("A"), new ContentId("A"), new ContentId("B"));
            Equal(new RunId("a"), new RunId("a"), new RunId("A"));
            Equal(new TransactionId("a"), new TransactionId("a"), new TransactionId("A"));
            Equal(Room("a", 1), Room("a", 1), Room("a", 2));
            Equal(new EntityId(Attempt("a", 1, "x"), 0), new EntityId(Attempt("a", 1, "x"), 0),
                new EntityId(Attempt("a", 1, "x"), 1));
            Equal(new DashId(Attempt("a", 1, "x"), 0), new DashId(Attempt("a", 1, "x"), 0),
                new DashId(Attempt("a", 1, "x"), 1));
            Equal(new EventId(Attempt("a", 1, "x"), 0, 0), new EventId(Attempt("a", 1, "x"), 0, 0),
                new EventId(Attempt("a", 1, "x"), 0, 1));
            Assert.That(new RunId("a").Equals((object)new TransactionId("a")), Is.False);
            Assert.That(new EntityId(Attempt("a", 1, "x"), 0).Equals(
                (object)new DashId(Attempt("a", 1, "x"), 0)), Is.False);
        }

        private static void Equal<T>(T first, T equal, T different) where T : IEquatable<T>
        {
            Assert.That(first.Equals(equal), Is.True);
            Assert.That(first.Equals((object)equal), Is.True);
            Assert.That(first.GetHashCode(), Is.EqualTo(equal.GetHashCode()));
            Assert.That(first.Equals(different), Is.False);
            Assert.That(first.Equals((object)different), Is.False);
        }

        [Test]
        public void Identifiers_SortByOrdinalAndNumericComponents()
        {
            CultureInfo previous = CultureInfo.CurrentCulture;
            try
            {
                foreach (string culture in new[] { "en-US", "tr-TR" })
                {
                    CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                    Ordered(new ContentId("A2"), new ContentId("A10"), new ContentId("A2"));
                    Ordered(new RunId("a"), new RunId("A"), new RunId("a"));
                    Ordered(new TransactionId("a"), new TransactionId("A"), new TransactionId("a"));
                    Ordered(Room("a", 10), Room("a", 2), Room("a", 10));
                    Ordered(Room("a", 1), Room("A", 10), Room("a", 1));
                    Ordered(new EntityId(Attempt("a", 1, "x"), 10), new EntityId(Attempt("a", 1, "x"), 2),
                        new EntityId(Attempt("a", 1, "x"), 10));
                    Ordered(new DashId(Attempt("a", 1, "x"), 10), new DashId(Attempt("a", 1, "x"), 2),
                        new DashId(Attempt("a", 1, "x"), 10));
                    Ordered(new EventId(Attempt("a", 1, "x"), 2, 10), new EventId(Attempt("a", 1, "x"), 2, 2),
                        new EventId(Attempt("a", 1, "x"), 2, 10));
                }
            }
            finally { CultureInfo.CurrentCulture = previous; }
        }

        private static void Ordered<T>(T input, T first, T second) where T : IComparable<T>
        {
            var values = new[] { input, first };
            Array.Sort(values);
            Assert.That(values, Is.EqualTo(new[] { first, second }));
        }

        [Test]
        public void ScopedIds_DistinguishVisitsAttemptsAndSequences()
        {
            var a = Attempt("run", 1, "a:b");
            var attempts = new[] { Attempt("run", 1, "a"), Attempt("run", 2, "a:b"),
                Attempt("other", 1, "a:b"), Attempt("run", 1, "b") };
            foreach (var other in attempts)
            {
                Assert.That(new EntityId(a, 0).CompareTo(new EntityId(other, 0)), Is.Not.EqualTo(0));
                Assert.That(new DashId(a, 0).CompareTo(new DashId(other, 0)), Is.Not.EqualTo(0));
                Assert.That(new EventId(a, 0, 0).CompareTo(new EventId(other, 0, 0)), Is.Not.EqualTo(0));
            }
            Assert.That(new EventId(a, 1, 2).CompareTo(new EventId(a, 2, 1)), Is.LessThan(0));
            Assert.That(new EntityId(Attempt("a:b", 1, "c"), 0).CompareTo(
                new EntityId(Attempt("a", 1, "b:c"), 0)), Is.Not.EqualTo(0));
        }
    }
}
