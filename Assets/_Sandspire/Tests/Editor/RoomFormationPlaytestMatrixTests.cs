using System.Collections.Generic;
using NUnit.Framework;
using static Sandspire.Editor.RoomFormationPlaytestMatrix;

namespace Sandspire.Tests.Editor
{
    public sealed class RoomFormationPlaytestMatrixTests
    {
        private static void CheckRows(IReadOnlyList<Row> rows,
            params (string tower, string template, string formation)[] expected)
        {
            Assert.That(rows.Count, Is.EqualTo(expected.Length));
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.That(rows[i].TowerId, Is.EqualTo(expected[i].tower));
                Assert.That(rows[i].TemplateId, Is.EqualTo(expected[i].template));
                Assert.That(rows[i].FormationId, Is.EqualTo(expected[i].formation));
            }
        }

        [Test]
        public void PermutedInputs_ProduceSameOrdinalRows()
        {
            var formations = new[] { "b", "A", "a" };
            var first = new[]
            {
                new Template("T02", "T02-01", new[] { "Z" }),
                new Template("T01", "T01-02", formations),
                new Template("T01", "T01-01", new[] { "B" })
            };
            var second = new[]
            {
                new Template("T01", "T01-01", new[] { "B" }),
                new Template("T01", "T01-02", new[] { "a", "b", "A" }),
                new Template("T02", "T02-01", new[] { "Z" })
            };
            var expected = new[]
            {
                ("T01", "T01-01", "B"), ("T01", "T01-02", "A"), ("T01", "T01-02", "a"),
                ("T01", "T01-02", "b"), ("T02", "T02-01", "Z")
            };
            CheckRows(Build(first), expected);
            CheckRows(Build(second), expected);
            Assert.That(first[0].TowerId, Is.EqualTo("T02"));
            Assert.That(formations, Is.EqualTo(new[] { "b", "A", "a" }));
        }

        [Test]
        public void SharedFormationId_ProducesOneRowPerTemplate()
        {
            var rows = Build(new[]
            {
                new Template("T01", "T01-02", new[] { "shared" }),
                new Template("T01", "T01-01", new[] { "unique", "shared" })
            });
            CheckRows(rows, ("T01", "T01-01", "shared"), ("T01", "T01-01", "unique"),
                ("T01", "T01-02", "shared"));
        }

        [Test]
        public void EmptyFormationList_ProducesExplicitUncoveredRow()
        {
            var rows = Build(new[]
            {
                new Template("T01", "T01-02", new[] { "F01" }),
                new Template("T01", "T01-01", new string[0])
            });
            CheckRows(rows, ("T01", "T01-01", null), ("T01", "T01-02", "F01"));
        }
    }
}
