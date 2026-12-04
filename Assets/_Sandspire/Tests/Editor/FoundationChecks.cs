using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Sandspire.Editor.Generators;
using UnityEngine;
using UnityEditor.PackageManager;

namespace Sandspire.Tests.Editor
{
    public static class FoundationChecks
    {
        public static void Run()
        {
            string root = FoundationGenerator.ProjectRoot;
            CheckProjectOutputs(root);
            CheckGraph(LiveContext(root));
            FoundationGraphChecks.Run(CheckGraph);
            Generation_PreservesBytesAndGuids();
            Debug.Log("Sandspire foundation checks passed: 21 assemblies, DAG, deterministic bytes and GUIDs.");
        }

        internal sealed class Context
        {
            public Dictionary<string, AssemblyDefinition> Graph = new Dictionary<string, AssemblyDefinition>();
            public Dictionary<string, List<string>> Guids = new Dictionary<string, List<string>>();
            public (string, string)[] Membership = Array.Empty<(string, string)>();
            public (string, string)[] Baseline = Array.Empty<(string, string)>();
            public Dictionary<string, int> Quotas = new Dictionary<string, int>();
            public (string, string, string)[] External = Array.Empty<(string, string, string)>();
            public HashSet<string> Pure = new HashSet<string>();
        }

        private static Context LiveContext(string root)
        {
            var context = new Context();
            string assets = Path.GetDirectoryName(root);
            foreach (string path in Directory.GetFiles(assets, "*.asmdef", SearchOption.AllDirectories))
            {
                var assembly = JsonUtility.FromJson<AssemblyDefinition>(File.ReadAllText(path));
                if (!context.Graph.ContainsKey(assembly.name)) context.Graph.Add(assembly.name, assembly);
                AddGuid(context, path, assembly.name);
            }
            foreach (string path in Directory.GetFiles(assets, "*.dll", SearchOption.AllDirectories))
                AddGuid(context, path, Path.GetFileName(path));
            foreach (var package in PackageInfo.GetAllRegisteredPackages())
                AddPackage(context, package.resolvedPath);
            context.Membership = ProductionMembership().Concat(TestAssemblyReferenceAllowlist.Entries
                .Select(entry => (entry.SourceAssembly, entry.TargetAssembly)))
                .ToArray();
            context.Baseline = new[] { ("Sandspire.Tests.EditMode", "Sandspire.Core") };
            context.Quotas = TestAssemblyReferenceAllowlist.Entries.GroupBy(entry => entry.SourceAssembly)
                .ToDictionary(group => group.Key, group => group.Min(entry => entry.Quota));
            context.Quotas.Add("Sandspire.Tests.EditMode", 1);
            context.External = FoundationLayout.ExternalReferences;
            context.Pure = new HashSet<string>(new[] { "Foundation", "Contracts", "Movement", "Combat", "Skills",
                "Enemies", "Bosses", "Rooms", "Economy", "Progression", "Runs", "Content" }
                .Select(name => "Sandspire." + name));
            return context;
        }

        private static void AddPackage(Context context, string root)
        {
            if (!Directory.Exists(root)) return;
            foreach (string path in Directory.GetFiles(root, "*.asmdef", SearchOption.AllDirectories))
                AddGuid(context, path, JsonUtility.FromJson<AssemblyDefinition>(File.ReadAllText(path)).name);
            foreach (string path in Directory.GetFiles(root, "*.dll", SearchOption.AllDirectories))
                AddGuid(context, path, Path.GetFileName(path));
        }

        internal static void AddGuid(Context context, string path, string name)
        {
            string meta = path + ".meta";
            string line = File.Exists(meta)
                ? File.ReadAllLines(meta).FirstOrDefault(value => value.StartsWith("guid: ")) : null;
            string guid = line == null ? "missing:" + path : line.Substring(6);
            if (!context.Guids.ContainsKey(guid)) context.Guids.Add(guid, new List<string>());
            context.Guids[guid].Add(name);
        }

        private static (string, string)[] ProductionMembership()
        {
            string[] modules = { "Foundation", "Contracts", "Movement", "Combat", "Skills", "Enemies", "Bosses",
                "Rooms", "Economy", "Progression", "Runs", "Content", "Gameplay.Unity", "Presentation", "UI",
                "Infrastructure", "Composition" };
            string[] features = { "Movement", "Combat", "Skills", "Enemies", "Bosses", "Rooms", "Economy",
                "Progression", "Runs" };
            var edges = new List<(string, string)>();
            foreach (string module in modules.Concat(new[] { "Editor", "Core" }))
            {
                string[] targets = ProductionTargets(module, modules, features);
                edges.AddRange(targets.Select(target => ("Sandspire." + module, "Sandspire." + target)));
            }
            return edges.ToArray();
        }

        private static string[] ProductionTargets(string module, string[] modules, string[] features)
        {
            return module switch
            {
                "Foundation" or "Core" => Array.Empty<string>(),
                "Contracts" => new[] { "Foundation" },
                "Combat" => new[] { "Foundation", "Contracts", "Movement" },
                "Skills" or "Enemies" or "Bosses" => new[] { "Foundation", "Contracts", "Combat" },
                _ => OtherTargets(module, modules, features)
            };
        }

        private static string[] OtherTargets(string module, string[] modules, string[] features)
        {
            return module switch
            {
                "Infrastructure" or "Progression" => new[] { "Foundation", "Contracts", "Economy" },
                "Runs" => new[] { "Foundation", "Contracts" }.Concat(features.Where(x => x != "Runs")).ToArray(),
                "Gameplay.Unity" => new[] { "Foundation", "Contracts", "Content" }.Concat(features).ToArray(),
                "Composition" => modules.Where(x => x != "Composition").ToArray(),
                "Editor" => modules,
                _ => new[] { "Foundation", "Contracts" }
            };
        }

        internal static void CheckGraph(Context context)
        {
            var graph = new Dictionary<string, string[]>();
            foreach (var item in context.Graph)
            {
                Require(!context.Pure.Contains(item.Key) || item.Value.noEngineReferences,
                    item.Key + ": noEngineReferences must be true");
                var resolved = ResolveField(context, item.Key, "references", item.Value.references);
                resolved.AddRange(ResolveField(
                    context, item.Key, "precompiledReferences", item.Value.precompiledReferences));
                graph.Add(item.Key, resolved.ToArray());
                int direct = resolved.Count(reference => reference != "Sandspire.Foundation" &&
                    reference != "Sandspire.Contracts");
                if (context.Quotas.TryGetValue(item.Key, out int quota))
                    Require(resolved.Count <= quota, item.Key + ": exceeded test policy quota");
                if (!IsTest(item.Key))
                    Require(direct <= ProductionLimit(item.Key), "Exceeded direct dependency limit: " + item.Key);
            }
            RequireAcyclic(graph);
        }

        private static List<string> ResolveField(Context context, string source, string field, string[] references)
        {
            var resolved = new List<string>();
            foreach (string reference in references ?? Array.Empty<string>())
            {
                string target = reference;
                string diagnostic = $"{source}: {field}: {reference}: ";
                if (reference.StartsWith("GUID:", StringComparison.Ordinal))
                {
                    Require(context.Guids.TryGetValue(reference.Substring(5), out var names),
                        diagnostic + "missing reference");
                    Require(names.Count == 1, diagnostic + "ambiguous reference");
                    target = names[0];
                }
                int matches = context.Guids.Values.SelectMany(names => names).Count(name => name == target);
                Require(matches > 0, diagnostic + "missing reference");
                Require(matches == 1, diagnostic + "ambiguous reference");
                Require(!context.Guids.Any(item => item.Value.Contains(target) && item.Value.Count != 1),
                    diagnostic + "ambiguous reference");
                Require(!context.Guids.Any(item => item.Key.StartsWith("missing:") && item.Value.Contains(target)),
                    diagnostic + "missing metadata");
                if (context.Graph.ContainsKey(target) && field == "references")
                {
                    Require(IsTest(source) || !IsTest(target),
                        $"Production assembly references tests: {source} -> {target}");
                    Require(context.Membership.Contains((source, target)) ||
                        context.Baseline.Contains((source, target)),
                        $"{source} -> {target}: missing policy membership");
                    resolved.Add(target);
                }
                else
                {
                    bool known = context.Graph.ContainsKey(target) ||
                        context.External.Any(entry => entry.Item3 == target);
                    Require(known, diagnostic + "unknown reference");
                    Require(context.External.Contains((source, field, target)), diagnostic + "unauthorized reference");
                }
            }
            return resolved;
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
            string[] paths = Directory.GetFiles(root, "*.asmdef", SearchOption.AllDirectories);
            Require(paths.Length == 21, $"Expected 21 assembly definitions, found {paths.Length}.");
            foreach (string path in paths)
                Require(Directory.EnumerateFiles(
                    Path.GetDirectoryName(path), "*.cs", SearchOption.AllDirectories).Any(),
                    "Assembly folder has no C# scripts: " + path);
            var assemblies = paths.Select(path =>
                JsonUtility.FromJson<AssemblyDefinition>(File.ReadAllText(path))).ToArray();
            Require(assemblies.Single(assembly => assembly.name == "Sandspire.Tests.PlayMode").defineConstraints
                .SequenceEqual(new[] { "UNITY_INCLUDE_TESTS" }),
                "PlayMode assembly must be restricted to test builds.");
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
        internal sealed class AssemblyDefinition
        {
            public string name = "";
            public string[] references = Array.Empty<string>();
            public string[] precompiledReferences = Array.Empty<string>();
            public bool noEngineReferences;
            public string[] defineConstraints = Array.Empty<string>();
        }
    }
}
