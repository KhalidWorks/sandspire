using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Sandspire.Editor.Generators;
using UnityEngine;

namespace Sandspire.Tests.Editor
{
    public static class FoundationChecks
    {
        public static void Run()
        {
            string root = FoundationGenerator.ProjectRoot;
            CheckAssemblyGraph(root);
            Cycle_IsRejected();
            Generation_PreservesBytesAndGuids(root);
            Debug.Log("Sandspire foundation checks passed: 21 assemblies, DAG, deterministic bytes and GUIDs.");
        }

        private static void CheckAssemblyGraph(string root)
        {
            string[] paths = Directory.GetFiles(root, "*.asmdef", SearchOption.AllDirectories);
            Require(paths.Length == 21, $"Expected 21 assembly definitions, found {paths.Length}.");
            var graph = new Dictionary<string, string[]>(StringComparer.Ordinal);
            var layout = FoundationLayout.Files();
            foreach (string path in paths.OrderBy(path => path, StringComparer.Ordinal))
            {
                string relative = Path.GetRelativePath(root, path).Replace('\\', '/');
                Require(layout.TryGetValue(relative, out string expectedJson), "Unexpected assembly path: " + relative);
                var actual = JsonUtility.FromJson<AssemblyDefinition>(File.ReadAllText(path));
                var expected = JsonUtility.FromJson<AssemblyDefinition>(expectedJson);
                CheckAssembly(actual, expected, relative);
                Require(!graph.ContainsKey(actual.name), "Duplicate assembly: " + actual.name);
                graph.Add(actual.name, actual.references);
            }

            RequireAcyclic(graph);
        }

        private static void CheckAssembly(AssemblyDefinition actual, AssemblyDefinition expected, string path)
        {
            Require(actual.name == expected.name, "Unexpected assembly name in " + path);
            Require(actual.references != null && actual.references.SequenceEqual(expected.references),
                "Unexpected or duplicate assembly references in " + path);
            Require(actual.includePlatforms != null && actual.includePlatforms.SequenceEqual(expected.includePlatforms),
                "Incorrect platform isolation in " + path);
            Require(!actual.autoReferenced && actual.overrideReferences, "Implicit assembly references in " + path);
            if (!IsTestAssembly(actual.name))
                Require(!actual.references.Any(IsTestAssembly), "Production assembly references tests in " + path);
            Require(actual.noEngineReferences == expected.noEngineReferences, "Incorrect engine access in " + path);

            int direct = actual.references.Count(reference =>
                reference != "Sandspire.Foundation" && reference != "Sandspire.Contracts");
            int limit = actual.name switch
            {
                "Sandspire.Editor" or "Sandspire.Composition" => int.MaxValue,
                "Sandspire.Gameplay.Unity" => 10,
                "Sandspire.Infrastructure" or "Sandspire.Presentation" or "Sandspire.UI" or "Sandspire.Runs" => 6,
                _ => 4
            };
            Require(direct <= limit, "Exceeded direct dependency limit in " + path);
        }

        private static bool IsTestAssembly(string name) =>
            name.StartsWith("Sandspire.Tests.", StringComparison.Ordinal);

        private static void RequireAcyclic(Dictionary<string, string[]> graph)
        {
            var visiting = new HashSet<string>(StringComparer.Ordinal);
            var visited = new HashSet<string>(StringComparer.Ordinal);
            foreach (string name in graph.Keys.OrderBy(name => name, StringComparer.Ordinal))
                Visit(name, graph, visiting, visited);
        }

        private static void Visit(string name, Dictionary<string, string[]> graph,
            HashSet<string> visiting, HashSet<string> visited)
        {
            if (visited.Contains(name))
                return;
            Require(graph.TryGetValue(name, out var references), "Unresolved assembly reference: " + name);
            Require(visiting.Add(name), "Assembly cycle at " + name);
            foreach (string reference in references)
                Visit(reference, graph, visiting, visited);
            visiting.Remove(name);
            visited.Add(name);
        }

        private static void Cycle_IsRejected()
        {
            var cycle = new Dictionary<string, string[]>(StringComparer.Ordinal)
            {
                ["A"] = new[] { "B" },
                ["B"] = new[] { "A" }
            };
            try
            {
                RequireAcyclic(cycle);
            }
            catch (InvalidDataException error) when (error.Message == "Assembly cycle at A")
            {
                return;
            }
            throw new InvalidDataException("The synthetic cycle was accepted.");
        }

        private static void Generation_PreservesBytesAndGuids(string projectRoot)
        {
            string reservation = Path.GetTempFileName();
            string scratch = reservation + ".sandspire";
            string root = Path.Combine(scratch, "_Sandspire");
            Directory.CreateDirectory(scratch);
            try
            {
                string definitionMeta = Path.Combine(root, "Runtime/Foundation/Sandspire.Foundation.asmdef.meta");
                Directory.CreateDirectory(Path.GetDirectoryName(definitionMeta));
                const string folderMeta = "fileFormatVersion: 2\nguid: aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\nfolderAsset: yes\n";
                const string assemblyMeta = "fileFormatVersion: 2\nguid: bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb\n";
                File.WriteAllText(root + ".meta", folderMeta);
                File.WriteAllText(definitionMeta, assemblyMeta);

                FoundationGenerator.GenerateAt(root);
                var generated = Snapshot(scratch);
                Require(File.ReadAllText(root + ".meta") == folderMeta, "Generation changed a folder GUID.");
                Require(File.ReadAllText(definitionMeta) == assemblyMeta, "Generation changed an assembly GUID.");
                FoundationGenerator.GenerateAt(root);
                var repeated = Snapshot(scratch);
                Require(generated.Count == repeated.Count, "Regeneration changed the output paths.");
                foreach (var file in generated)
                    Require(repeated.TryGetValue(file.Key, out var bytes) && bytes.SequenceEqual(file.Value),
                        "Regeneration changed bytes or a GUID in " + file.Key);

                CheckProjectOutputs(projectRoot);
            }
            finally
            {
                Directory.Delete(scratch, true);
                File.Delete(reservation);
            }
        }

        private static SortedDictionary<string, byte[]> Snapshot(string folder)
        {
            var files = new SortedDictionary<string, byte[]>(StringComparer.Ordinal);
            foreach (string path in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
                files.Add(Path.GetRelativePath(folder, path), File.ReadAllBytes(path));
            return files;
        }

        private static void CheckProjectOutputs(string root)
        {
            foreach (string folder in FoundationLayout.Folders())
                Require(Directory.Exists(Path.Combine(root, folder)), "Missing generated folder: " + folder);

            foreach (var file in FoundationLayout.Files())
            {
                string path = Path.Combine(root, file.Key);
                Require(File.ReadAllBytes(path).SequenceEqual(Encoding.UTF8.GetBytes(file.Value)),
                    "Generated asset differs from the layout: " + file.Key);
            }

            var guids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var assets = Directory.EnumerateFileSystemEntries(root, "*", SearchOption.AllDirectories)
                .Where(path => !path.EndsWith(".meta", StringComparison.Ordinal)).Prepend(root);
            foreach (string path in assets)
            {
                string line = File.ReadLines(path + ".meta").Single(value => value.StartsWith("guid: ", StringComparison.Ordinal));
                bool valid = Guid.TryParseExact(line.Substring(6), "N", out var guid) && guid != Guid.Empty;
                Require(valid && guids.Add(line), "Invalid or duplicate asset GUID: " + path);
            }
        }

        private static void Require(bool condition, string error)
        {
            if (!condition)
                throw new InvalidDataException(error);
        }

        [Serializable]
        private sealed class AssemblyDefinition
        {
            public string name = "";
            public string[] references = null;
            public string[] includePlatforms = null;
            public bool autoReferenced = true;
            public bool overrideReferences = false;
            public bool noEngineReferences = false;
        }
    }
}
