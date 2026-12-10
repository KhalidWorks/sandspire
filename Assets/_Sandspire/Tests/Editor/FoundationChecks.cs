using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Sandspire.Editor.Generators;
using UnityEngine;
using UnityEditor.PackageManager;
using Layout = Sandspire.Editor.Generators.FoundationLayout;

namespace Sandspire.Tests.Editor
{
    public static class FoundationChecks
    {
        public static void Run()
        {
            string root = FoundationGenerator.ProjectRoot;
            CheckProjectOutputs(root);
            TestAssemblies_UseLockedUtfSettings();
            CheckGraph(LiveContext(root));
            FoundationGraphChecks.Run(CheckGraph);
            ProductionMembership_RejectsUnlistedRunsFeature();
            Generation_PreservesBytesAndGuids();
            Debug.Log("Sandspire foundation checks passed: 21 assemblies, DAG, deterministic bytes and GUIDs.");
        }

        internal sealed class Context
        {
            public Dictionary<string, AssemblyDefinition> Graph = new Dictionary<string, AssemblyDefinition>();
            public List<(string path, AssemblyDefinition assembly)> Sources = new List<(string, AssemblyDefinition)>();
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
                context.Sources.Add((path, assembly));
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
            foreach (var group in TestAssemblyReferenceAllowlist.Entries.GroupBy(entry => entry.SourceAssembly))
            {
                Require(group.Select(entry => entry.Quota).Distinct().Count() == 1,
                    group.Key + ": conflicting shared policy quotas");
                context.Quotas.Add(group.Key, group.First().Quota);
            }
            Require(!context.Quotas.ContainsKey("Sandspire.Tests.EditMode"),
                "Sandspire.Tests.EditMode: shared and legacy quota collision");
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
            // Architecture section 3, rows 17–18: Composition uses runtime modules; Editor uses production modules.
            var targets = new Dictionary<string, string[]>
            {
                ["Foundation"] = Array.Empty<string>(), ["Core"] = Array.Empty<string>(),
                ["Contracts"] = new[] { "Foundation" },
                ["Movement"] = new[] { "Foundation", "Contracts" },
                ["Combat"] = new[] { "Foundation", "Contracts", "Movement" },
                ["Skills"] = new[] { "Foundation", "Contracts", "Combat" },
                ["Enemies"] = new[] { "Foundation", "Contracts", "Combat" },
                ["Bosses"] = new[] { "Foundation", "Contracts", "Combat" },
                ["Rooms"] = new[] { "Foundation", "Contracts" },
                ["Economy"] = new[] { "Foundation", "Contracts" },
                ["Progression"] = new[] { "Foundation", "Contracts", "Economy" },
                ["Runs"] = new[] { "Foundation", "Contracts" },
                ["Content"] = new[] { "Foundation", "Contracts" },
                ["Gameplay.Unity"] = new[] { "Foundation", "Contracts", "Movement", "Combat", "Skills", "Enemies",
                    "Bosses", "Rooms", "Economy", "Progression", "Runs", "Content" },
                ["Presentation"] = new[] { "Foundation", "Contracts" },
                ["UI"] = new[] { "Foundation", "Contracts" },
                ["Infrastructure"] = new[] { "Foundation", "Contracts", "Economy" },
                ["Composition"] = new[] { "Foundation", "Contracts", "Movement", "Combat", "Skills", "Enemies",
                    "Bosses", "Rooms", "Economy", "Progression", "Runs", "Content", "Gameplay.Unity",
                    "Presentation", "UI", "Infrastructure" },
                ["Editor"] = new[] { "Foundation", "Contracts", "Movement", "Combat", "Skills", "Enemies",
                    "Bosses", "Rooms", "Economy", "Progression", "Runs", "Content", "Gameplay.Unity",
                    "Presentation", "UI", "Infrastructure", "Composition" }
            };
            return targets.SelectMany(row => row.Value.Select(target =>
                ("Sandspire." + row.Key, "Sandspire." + target))).ToArray();
        }
        private static void ProductionMembership_RejectsUnlistedRunsFeature()
        {
            var context = new Context();
            foreach (string name in new[] { "Runs", "Foundation", "Contracts", "Combat" })
            {
                string full = "Sandspire." + name;
                context.Graph.Add(full, new AssemblyDefinition { name = full, noEngineReferences = true });
                context.Guids.Add(full, new List<string> { full });
            }
            context.Graph["Sandspire.Runs"].references = new[] { "Sandspire.Combat" };
            context.Membership = new[] { ("Sandspire.Runs", "Sandspire.Foundation"),
                ("Sandspire.Runs", "Sandspire.Contracts") };
            try { CheckGraph(context); }
            catch (InvalidDataException error) when (error.Message.Contains("Sandspire.Runs") &&
                error.Message.Contains("Sandspire.Combat") && error.Message.Contains("missing policy membership"))
            { return; }
            throw new InvalidDataException("Expected Runs to Combat membership rejection within ceiling 6.");
        }
        internal static void CheckGraph(Context context)
        {
            var graph = new Dictionary<string, string[]>();
            foreach (var item in context.Sources.Count == 0
                ? (IEnumerable<AssemblyDefinition>)context.Graph.Values
                : context.Sources.Select(source => source.assembly))
            {
                string name = item.name;
                Require(!context.Pure.Contains(name) || item.noEngineReferences,
                    name + ": noEngineReferences must be true");
                var resolved = ResolveField(context, name, "references", item.references);
                resolved.AddRange(ResolveField(
                    context, name, "precompiledReferences", item.precompiledReferences));
                graph[name] = resolved.ToArray();
                int direct = resolved.Count(reference => reference != "Sandspire.Foundation" &&
                    reference != "Sandspire.Contracts");
                if (context.Quotas.TryGetValue(name, out int quota))
                    Require(resolved.Count <= quota, name + ": exceeded test policy quota");
                if (!IsTest(name))
                    Require(direct <= ProductionLimit(name), "Exceeded direct dependency limit: " + name);
            }
            Require(context.Sources.GroupBy(item => item.assembly.name).All(group => group.Count() == 1),
                "Ambiguous duplicate assembly names: " + string.Join(", ", context.Sources
                    .GroupBy(item => item.assembly.name).Where(group => group.Count() > 1)
                    .Select(group => group.Key + " (" + string.Join(", ", group.Select(item => item.path)) + ")")));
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
                        (source == "Sandspire.Tests.EditMode" && context.Baseline.Contains((source, target))),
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
        private static void TestAssemblies_UseLockedUtfSettings()
        {
            string[] packages = FoundationLayout.AvailablePackages();
            string[] expectedPackages = { "com.unity.test-framework", "com.unity.ext.nunit",
                "com.unity.test-framework.performance" };
            Require(expectedPackages.All(packages.Contains), "Locked test packages are unavailable.");
            TestPackageAvailabilityFixture(expectedPackages);
            TestExternalPolicyFixture(expectedPackages);
            foreach (string kind in new[] { "Core", "Editor", "PlayMode" })
            {
                bool editor = kind != "PlayMode";
                var a = JsonUtility.FromJson<AssemblyDefinition>(Layout.TestAssembly("Tests." + kind, packages));
                string[] runners = editor ? new[] { "UnityEngine.TestRunner", "UnityEditor.TestRunner" } :
                    new[] { "UnityEngine.TestRunner" };
                Require(runners.All(a.references.Contains), kind + ": missing runners");
                Require(a.references.Contains("Unity.PerformanceTesting"), kind + ": missing performance");
                Require(editor || !a.references.Contains("UnityEditor.TestRunner"), kind + ": Editor runner");
                Require(a.precompiledReferences.SequenceEqual(new[] { "nunit.framework.dll" }), kind + ": NUnit");
                Require(a.includePlatforms.SequenceEqual(editor ? new[] { "Editor" } : Array.Empty<string>()),
                    kind + ": platforms");
                Require(a.defineConstraints.SequenceEqual(editor ? Array.Empty<string>() :
                    new[] { "UNITY_INCLUDE_TESTS" }), kind + ": constraints");
                Require(a.overrideReferences && !a.autoReferenced && !a.noEngineReferences, kind + ": flags");
                var emptyJson = FoundationLayout.TestAssembly("Tests." + kind, Array.Empty<string>());
                var empty = JsonUtility.FromJson<AssemblyDefinition>(emptyJson);
                Require(!empty.references.Any(value => value.StartsWith("Unity", StringComparison.Ordinal)) &&
                    empty.precompiledReferences.Length == 0, kind + ": unavailable packages");
            }
        }
        private static void TestPackageAvailabilityFixture(string[] packages)
        {
            string compact = "{\"dependencies\":{" + string.Join(",", packages.Select(p => "\"" + p + "\":{}")) + "}}";
            string pretty = "{\n \"dependencies\" : {\n" +
                string.Join(",\n", packages.Reverse().Select(p => "  \"" + p + "\" : {}")) + "\n }\n}";
            Require(FoundationLayout.AvailablePackages(compact).SequenceEqual(packages), "Compact lock packages.");
            Require(FoundationLayout.AvailablePackages(pretty).SequenceEqual(packages), "Pretty lock packages.");
            string nested = "{\"dependencies\":{\"other\":{\"dependencies\":{\"" + packages[1] + "\":\"1\"}}," +
                "\"" + packages[0] + "\":{}}}";
            Require(FoundationLayout.AvailablePackages(nested).SequenceEqual(new[] { packages[0] }), "Nested package.");
        }
        private static void TestExternalPolicyFixture(string[] packages)
        {
            var policy = new[] { ("Sandspire.Tests.Core", "references", "UnityEngine.TestRunner"),
                ("Sandspire.Tests.Editor", "references", "UnityEditor.TestRunner"),
                ("Sandspire.Tests.Core", "references", "nunit.framework.dll"),
                ("Sandspire.Tests.PlayMode", "references", "UnityEditor.TestRunner") };
            var c = JsonUtility.FromJson<AssemblyDefinition>(Layout.TestAssembly("Tests.Core", packages, policy));
            Require(c.references.Contains("UnityEngine.TestRunner") &&
                !c.references.Contains("UnityEditor.TestRunner") && !c.references.Contains("nunit.framework.dll") &&
                c.precompiledReferences.Length == 0,
                "External policy consumer or field was ignored.");
            var playJson = FoundationLayout.TestAssembly("Tests.PlayMode", packages, policy);
            var play = JsonUtility.FromJson<AssemblyDefinition>(playJson);
            Require(!play.references.Contains("UnityEditor.TestRunner"), "PlayMode included Editor runner.");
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
            public bool autoReferenced;
            public bool overrideReferences;
            public string[] includePlatforms = Array.Empty<string>();
            public string[] defineConstraints = Array.Empty<string>();
        }
    }
}
