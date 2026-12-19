using System;
using NUnit.Framework;
using Sandspire.Editor;

namespace Sandspire.Tests.Editor
{
    public sealed class MeshLodOrderAuditTests
    {
        [Test]
        public void MissingTiers_ReportEachGapAndCheckPresentPairs()
        {
            Assert.That(MeshLodOrderAudit.Audit("mesh", null, 3, 3), Is.EqualTo(new[] {
                "mesh: LOD0 missing", "mesh: LOD1 (3) -> LOD2 (3) does not decrease" }));
            Assert.That(MeshLodOrderAudit.Audit("mesh", 3, null, 4), Is.EqualTo(new[] {
                "mesh: LOD1 missing" }));
            Assert.That(MeshLodOrderAudit.Audit("mesh", 3, 4, null), Is.EqualTo(new[] {
                "mesh: LOD0 (3) -> LOD1 (4) does not decrease", "mesh: LOD2 missing" }));
            Assert.That(MeshLodOrderAudit.Audit("mesh", null, null, null), Is.EqualTo(new[] {
                "mesh: LOD0 missing", "mesh: LOD1 missing", "mesh: LOD2 missing" }));
        }

        [Test]
        public void EqualCounts_ReportEachEqualAdjacentPair()
        {
            Assert.That(MeshLodOrderAudit.Audit("equal", 0, 0, 0), Is.EqualTo(new[] {
                "equal: LOD0 (0) -> LOD1 (0) does not decrease",
                "equal: LOD1 (0) -> LOD2 (0) does not decrease" }));
        }

        [Test]
        public void InvertedCounts_ReportIncreasingAdjacentPairs()
        {
            Assert.That(MeshLodOrderAudit.Audit("a", 1, 3, 2), Is.EqualTo(new[] {
                "a: LOD0 (1) -> LOD1 (3) does not decrease" }));
            Assert.That(MeshLodOrderAudit.Audit("b", 3, 1, 2), Is.EqualTo(new[] {
                "b: LOD1 (1) -> LOD2 (2) does not decrease" }));
            Assert.That(MeshLodOrderAudit.Audit("c", 1, 2, 3), Is.EqualTo(new[] {
                "c: LOD0 (1) -> LOD1 (2) does not decrease",
                "c: LOD1 (2) -> LOD2 (3) does not decrease" }));
        }

        [Test]
        public void DecreasingCounts_ReturnNoFindings()
        {
            Assert.That(MeshLodOrderAudit.Audit("mesh", 3, 1, 0), Is.Empty);
        }

        [TestCase(-1, 1, 0)]
        [TestCase(2, -1, 0)]
        [TestCase(2, 1, -1)]
        public void NegativeCount_ThrowsArgumentOutOfRange(int lod0, int lod1, int lod2)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => MeshLodOrderAudit.Audit("mesh", lod0, lod1, lod2));
        }
    }
}
