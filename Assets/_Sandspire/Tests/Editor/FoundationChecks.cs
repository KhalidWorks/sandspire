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
            CheckProjectOutputs(root);
            CheckGraph(ReadGraph(root), TestAssemblyReferenceAllowlist.Entries
                .Select(entry => (entry.SourceAssembly, entry.TargetAssembly)).ToArray());
            FoundationGraphChecks.Run(CheckGraph);
            Generation_PreservesBytesAndGuids();
            Debug.Log("Sandspire foundation checks passed: 21 assemblies, DAG, deterministic bytes and GUIDs.");
        }

        private static Dictionary<string, string[]> ReadGraph(string root)
        {
            string[] paths = Directory.GetFiles(root, "*.asmdef", SearchOption.AllDirectories);
            Require(paths.Length == 21, $"Expected 21 assembly definitions, found {paths.Length}.");
            foreach (string path in paths)
                Require(Directory.EnumerateFiles(Path.GetDirectoryName(path), "*.cs", SearchOption.AllDirectories).Any(),
                    "Assembly folder has no C# scripts: " + path);
            var assemblies = paths.Select(path => JsonUtility.FromJson<AssemblyDefinition>(File.ReadAllText(path))).ToArray();
            Require(assemblies.Single(assembly => assembly.name == "Sandspire.Tests.PlayMode").defineConstraints
                .SequenceEqual(new[] { "UNITY_INCLUDE_TESTS" }), "PlayMode assembly must be restricted to test builds.");
            return assemblies.ToDictionary(assembly => assembly.name, assembly => assembly.references, StringComparer.Ordinal);
        }

        internal static void CheckGraph(Dictionary<string, string[]> graph, (string, string)[] policy)
        {
            foreach (var assembly in graph)
            {
                if (IsTest(assembly.Key))
                {
                    foreach (string reference in assembly.Value)
                        Require(policy.Contains((assembly.Key, reference)),
                            $"{assembly.Key} -> {reference}: missing policy membership");
                    continue;
                }
                int direct = assembly.Value.Count(reference =>
                    reference != "Sandspire.Foundation" && reference != "Sandspire.Contracts");
                int limit = ProductionLimit(assembly.Key);
                Require(direct <= limit, "Exceeded direct dependency limit: " + assembly.Key);
                foreach (string reference in assembly.Value)
                    Require(!IsTest(reference), $"Production assembly references tests: {assembly.Key} -> {reference}");
            }
            RequireAcyclic(graph);
        }

        private static int ProductionLimit(string name) => name switch
        {
            "Sandspire.Editor" or "Sandspire.Composition" => int.MaxValue,
            "Sandspire.Gameplay.Unity" => 10,
            "Sandspire.Runs" or "Sandspire.Infrastructure" or "Sandspire.Presentation" or "Sandspire.UI" => 6,
            _ => 4
        };

        private static bool IsTest(string name) => name.StartsWith("Sandspire.Tests.", StringComparison.Ordinal);

        private static void RequireAcyclic(Dictionary<string, string[]> graph)
        {
            var open = new HashSet<string>(StringComparer.Ordinal);
            var done = new HashSet<string>(StringComparer.Ordinal);
            foreach (string name in graph.Keys.OrderBy(name => name, StringComparer.Ordinal))
                Visit(name, graph, open, done);
        }

        private static void Visit(string name, Dictionary<string, string[]> graph, HashSet<string> open, HashSet<string> done)
        {
            if (done.Contains(name))
                return;
            Require(graph.TryGetValue(name, out var references), "Unresolved assembly reference: " + name);
            Require(open.Add(name), "Assembly cycle at " + name);
            foreach (string reference in references)
                Visit(reference, graph, open, done);
            open.Remove(name);
            done.Add(name);
        }

        private static void Generation_PreservesBytesAndGuids()
        {
            string reservation = Path.GetTempFileName();
            string scratch = reservation + ".sandspire";
            string root = Path.Combine(scratch, "_Sandspire");
            const string existingMeta = "fileFormatVersion: 2\nguid: aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\nfolderAsset: yes\n";
            try
            {
                Directory.CreateDirectory(scratch);
                SeedOutputs(FoundationGenerator.ProjectRoot, root);
                File.WriteAllText(root + ".meta", existingMeta);
                var before = Snapshot(scratch);
                FoundationGenerator.GenerateAt(root);
                Require(File.ReadAllText(root + ".meta") == existingMeta, "Generation changed an existing GUID.");
                CompareSnapshots(before, Snapshot(scratch));
                FoundationGenerator.GenerateAt(root);
                CompareSnapshots(before, Snapshot(scratch));
            }
            finally
            {
                File.Delete(reservation);
                if (Directory.Exists(scratch))
                    Directory.Delete(scratch, true);
            }
        }

        private static void SeedOutputs(string source, string target)
        {
            Directory.CreateDirectory(target);
            File.Copy(source + ".meta", target + ".meta");
            foreach (var file in FoundationLayout.Files())
            {
                string relative = file.Key;
                string folder = Path.GetDirectoryName(relative);
                while (!string.IsNullOrEmpty(folder))
                {
                    string destination = Path.Combine(target, folder);
                    Directory.CreateDirectory(destination);
                    File.Copy(Path.Combine(source, folder) + ".meta", destination + ".meta", true);
                    folder = Path.GetDirectoryName(folder);
                }
                string path = Path.Combine(target, relative);
                File.Copy(Path.Combine(source, relative), path);
                if (Path.GetFileName(path) != ".gitkeep")
                    File.Copy(Path.Combine(source, relative) + ".meta", path + ".meta");
            }
        }

        private static Dictionary<string, byte[]> Snapshot(string folder) =>
            Directory.GetFiles(folder, "*", SearchOption.AllDirectories)
                .ToDictionary(path => Path.GetRelativePath(folder, path), File.ReadAllBytes, StringComparer.Ordinal);

        private static void CompareSnapshots(Dictionary<string, byte[]> before, Dictionary<string, byte[]> after)
        {
            Require(before.Count == after.Count, "Regeneration changed the output paths.");
            foreach (var file in before)
                Require(after.TryGetValue(file.Key, out var bytes) && bytes.SequenceEqual(file.Value),
                    "Regeneration changed bytes or a GUID: " + file.Key);
        }

        private static void CheckProjectOutputs(string root)
        {
            foreach (var file in FoundationLayout.Files())
                Require(Encoding.UTF8.GetString(File.ReadAllBytes(Path.Combine(root, file.Key))).Replace("\r\n", "\n") ==
                    file.Value.Replace("\r\n", "\n"),
                    "Generated asset differs from the layout: " + file.Key);

            var guids = new HashSet<Guid>();
            foreach (string meta in Directory.GetFiles(root, "*.meta", SearchOption.AllDirectories))
                Require(File.Exists(meta[..^5]) || Directory.Exists(meta[..^5]), "Orphan metadata: " + meta);
            var assets = Directory.GetFileSystemEntries(root, "*", SearchOption.AllDirectories).Prepend(root);
            foreach (string path in assets)
            {
                if (path.EndsWith(".meta", StringComparison.Ordinal) || Path.GetFileName(path) == ".gitkeep")
                    continue;
                string meta = path + ".meta";
                Require(File.Exists(meta), "Missing metadata: " + meta);
                string[] lines = File.ReadAllLines(meta)
                    .Where(value => value.StartsWith("guid:", StringComparison.Ordinal)).ToArray();
                Require(ValidGuid(lines, guids), "Invalid or duplicate GUID: " + meta);
            }
        }

        private static bool ValidGuid(string[] lines, HashSet<Guid> guids) =>
            lines.Length == 1 && lines[0].StartsWith("guid: ", StringComparison.Ordinal) &&
            Guid.TryParseExact(lines[0].Substring(6), "N", out var guid) && guid != Guid.Empty && guids.Add(guid);

        private static void Require(bool condition, string error)
        {
            if (!condition)
                throw new InvalidDataException(error);
        }

        [Serializable]
        private sealed class AssemblyDefinition
        {
            public string name = "";
            public string[] references = Array.Empty<string>();
            public string[] defineConstraints = Array.Empty<string>();
        }
    }
}
