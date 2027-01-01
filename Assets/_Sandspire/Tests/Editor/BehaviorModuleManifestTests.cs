using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Sandspire.Content;
using Sandspire.Editor.Generators;
using UnityEditor;

namespace Sandspire.Tests.Editor
{
    public sealed class BehaviorModuleManifestTests
    {
        private static readonly string[] _supportedIds =
        {
            "approach", "directional_shield", "melee_attack", "ranged_attack", "revival", "summon", "weak_point"
        };

        [Test]
        public void Manifest_ContainsSupportedIdsInOrdinalOrder()
        {
            Assert.That(BehaviorModuleManifest.Ids, Is.EqualTo(_supportedIds));

            const string manifest = ContentCatalogGenerator.ManifestOutput;
            string path = Path.Combine(FoundationGenerator.ProjectRoot, manifest);
            byte[] expected = Encoding.UTF8.GetBytes(ContentCatalogGenerator.RenderManifest(_supportedIds));
            Assert.That(File.ReadAllBytes(path).SequenceEqual(expected), Is.True);
            AssertImportedGuid(manifest);
            AssertImportedGuid("Tests/Editor/BehaviorModuleManifestTests.cs");
        }

        [Test]
        public void RenderManifest_IsStableAcrossInputOrder()
        {
            string first = ContentCatalogGenerator.RenderManifest(new[] { "weak_point", "approach", "summon" });
            string second = ContentCatalogGenerator.RenderManifest(new[] { "summon", "weak_point", "approach" });
            Assert.That(Encoding.UTF8.GetBytes(first).SequenceEqual(Encoding.UTF8.GetBytes(second)), Is.True);
        }

        [TestCase(null, 0)]
        [TestCase(null, 1)]
        [TestCase("", 1)]
        [TestCase("Approach", 1)]
        [TestCase("weak__point", 1)]
        [TestCase("_weak", 1)]
        [TestCase("weak_", 1)]
        [TestCase("approach\n", 1)]
        [TestCase("weak\"point", 1)]
        [TestCase("weak\\point", 1)]
        [TestCase("summon", 2)]
        public void RenderManifest_RejectsInvalidRegistrations(string id, int count)
        {
            var registrations = count == 0 ? null : Enumerable.Repeat(id, count);
            var expected = registrations == null ? typeof(ArgumentNullException) : typeof(ArgumentException);
            Assert.Throws(expected, () => ContentCatalogGenerator.RenderManifest(registrations));
        }

        private static void AssertImportedGuid(string relativePath)
        {
            string companion = File.ReadAllText(Path.Combine(FoundationGenerator.ProjectRoot, relativePath + ".meta"));
            Match guid = Regex.Match(companion, @"(?m)^guid: ([0-9a-f]{32})\r?$");
            Assert.That(guid.Success, Is.True, relativePath);
            Assert.That(AssetDatabase.AssetPathToGUID("Assets/_Sandspire/" + relativePath),
                Is.EqualTo(guid.Groups[1].Value), relativePath);
        }
    }
}
