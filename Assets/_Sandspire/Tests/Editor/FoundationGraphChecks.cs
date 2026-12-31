using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Sandspire.Tests.Editor
{
    internal static class FoundationGraphChecks
    {
        private const string Prefix = "Sandspire.";
        private delegate void Validator(Dictionary<string, string[]> graph, (string, string)[] policy);

        internal static void Run(Action<FoundationChecks.Context> check)
        {
            Validator validate = (graph, policy) => check(Fixture(graph, policy));
            BaselineEdges_MatchPythonMembership(validate);
            SameCountDag_RequiresListedEdges(validate);
            FoundationAndContracts_RequireMembership(validate);
            Cycle_IsRejected(validate);
            MissingReference_IsRejected(validate);
            ResolutionDiagnostics_AreEnforced(check);
            ProductionLimits_ArePreserved(validate);
            ProductionToTest_IsRejected(validate);
            ExternalPolicy_IsConsumerAndFieldSpecific(check);
            ReferenceResolution_RejectsMissingAndAmbiguous(check);
            ExternalReferences_DoNotCount(check);
            ExternalReferences_StayOutsideDag(check);
            PureAssemblies_RequireNoEngineReferences(check);
            PlatformExclusivePair_ResolvesOnce(check);
            SharedEditorTarget_IsAmbiguous(check);
            SharedAndroidTarget_IsAmbiguous(check);
            MissingAndroidTarget_IsMissing(check);
            MissingPluginMetadata_IsRejected(check);
            UnavailablePluginImporter_PreservesLegacyResolution(check);
        }

        private static void PlatformExclusivePair_ResolvesOnce(Action<FoundationChecks.Context> check) =>
            CheckDll(check, (null, true), (true, false), (false, true));
        private static void SharedEditorTarget_IsAmbiguous(Action<FoundationChecks.Context> check) =>
            CheckDll(check, ("ambiguous reference", true), (true, false), (true, false), (false, true));
        private static void SharedAndroidTarget_IsAmbiguous(Action<FoundationChecks.Context> check) =>
            CheckDll(check, ("ambiguous reference", true), (true, false), (false, true), (false, true));
        private static void MissingAndroidTarget_IsMissing(Action<FoundationChecks.Context> check)
        {
            CheckDll(check, ("missing reference", true), (true, false), (false, false));
            CheckDll(check, ("missing reference", true), (false, true), (false, false));
        }
        private static void MissingPluginMetadata_IsRejected(Action<FoundationChecks.Context> check) =>
            CheckDll(check, ("missing metadata", false), (true, true));
        private static void UnavailablePluginImporter_PreservesLegacyResolution(Action<FoundationChecks.Context> check)
        {
            CheckDll(check, (null, true), new (bool, bool)?[] { null });
            CheckDll(check, ("ambiguous reference", true), null, null);
        }
        private static void CheckDll(Action<FoundationChecks.Context> check, (string reason, bool metadata) expected,
            params (bool, bool)?[] targets)
        {
            const string field = "precompiledReferences", dll = "Example.dll";
            var context = Fixture(Graph(new[] { ("A", "B") }), new[] { ("A", "B") });
            context.External = new[] { ("A", field, dll) };
            for (int index = 0; index < targets.Length; index++)
            {
                string guid = (expected.metadata ? "plugin" : "missing:plugin") + index;
                context.Guids.Add(guid, new List<string> { dll });
                if (expected.metadata) context.PluginTargets.Add(guid, targets[index]);
            }
            if (expected.reason != null) RejectReference(check, context, field, (dll, expected.reason));
            else { SetReference(context, field, dll); check(context); }
        }

        private static void BaselineEdges_MatchPythonMembership(Validator check)
        {
            var edges = new[] { ("Tests.Core", "Foundation"), ("Tests.PlayMode", "Foundation"),
                ("Tests.PlayMode", "Gameplay.Unity"), ("Tests.Editor", "Foundation"), ("Tests.Editor", "Editor") };
            var policy = Full(edges);
            var graph = Graph(Full(new[] { ("Tests.Core", "Foundation"), ("Tests.PlayMode", "Foundation"),
                ("Tests.PlayMode", "Gameplay.Unity"), ("Tests.Editor", "Foundation"), ("Tests.Editor", "Editor") }));
            check(graph, policy);
            UnityEngine.Debug.Log("BaselineEdges_MatchPythonMembership: full accepted");
            foreach (var edge in policy)
                Reject(check, graph, policy.Where(item => item != edge).ToArray(),
                    (edge.Item1, edge.Item2, "missing policy membership"));
        }

        private static void SameCountDag_RequiresListedEdges(Validator check)
        {
            var policy = Full(new[] { ("Tests.Core", "Foundation"), ("Tests.Core", "Contracts"),
                ("Tests.Core", "Movement"), ("Tests.PlayMode", "Foundation"), ("Tests.PlayMode", "Combat"),
                ("Tests.Editor", "Foundation"), ("Tests.Editor", "Editor") });
            var graph = Graph(Full(new[] { ("Tests.Core", "Foundation"), ("Tests.Core", "Contracts"),
                ("Tests.Core", "Movement"), ("Tests.PlayMode", "Foundation"), ("Tests.PlayMode", "Combat"),
                ("Tests.Editor", "Foundation"), ("Tests.Editor", "Editor") }));
            graph[Prefix + "Content"] = Array.Empty<string>();
            check(graph, policy);
            UnityEngine.Debug.Log("SameCountDag_RequiresListedEdges: listed accepted");
            graph[Prefix + "Tests.Core"][2] = Prefix + "Content";
            Reject(check, graph, policy, (Prefix + "Tests.Core", Prefix + "Content", "missing policy membership"));
        }

        private static void FoundationAndContracts_RequireMembership(Validator check)
        {
            var policy = Full(new[] { ("Tests.Core", "Foundation"), ("Tests.Core", "Contracts") });
            var graph = Graph(Full(new[] { ("Tests.Core", "Foundation"), ("Tests.Core", "Contracts") }));
            check(graph, policy);
            UnityEngine.Debug.Log("FoundationAndContracts_RequireMembership: full accepted");
            foreach (var edge in policy)
                Reject(check, graph, policy.Where(item => item != edge).ToArray(),
                    (edge.Item1, edge.Item2, "missing policy membership"));
        }

        private static void Cycle_IsRejected(Validator check)
        {
            var edges = new[] { ("A", "B"), ("B", "A") };
            var graph = Graph(edges);
            Reject(check, graph, edges, ("Assembly cycle", "A", "cycle"));
        }

        private static void MissingReference_IsRejected(Validator check)
        {
            var graph = Graph(new[] { ("A", "Missing") });
            graph.Remove("Missing");
            Reject(check, graph, Array.Empty<(string, string)>(), ("A", "references: Missing", "missing"));
        }

        private static void ResolutionDiagnostics_AreEnforced(Action<FoundationChecks.Context> check)
        {
            foreach (string field in new[] { "references", "precompiledReferences" })
            {
                var context = Fixture(Graph(new[] { ("A", "B") }), new[] { ("A", "B") });
                context.Graph["A"].references = Array.Empty<string>();
                context.External = new[] { ("A", field, "External") };
                context.Guids.Add("external-guid", new List<string> { "External" });
                context.Guids.Add("unknown-guid", new List<string> { "Unknown" });
                foreach (string reference in new[] { "External", "GUID:external-guid" })
                {
                    SetReference(context, field, reference);
                    check(context);
                }
                foreach (var sample in new[] { ("Absent", "missing"), ("GUID:absent", "missing"),
                    ("Unknown", "unknown"), ("GUID:unknown-guid", "unknown") })
                    RejectReference(check, context, field, sample);
                context.External = new[] { ("Other", field, "External") };
                foreach (string reference in new[] { "External", "GUID:external-guid" })
                    RejectReference(check, context, field, (reference, "unauthorized"));
                string path = Path.GetTempFileName();
                try { FoundationChecks.AddGuid(context, path, "B"); }
                finally { File.Delete(path); }
                RejectReference(check, context, field, ("B", "ambiguous"));
                RejectReference(check, context, field, ("GUID:B", "ambiguous"));
            }
        }

        private static void ExternalPolicy_IsConsumerAndFieldSpecific(Action<FoundationChecks.Context> check)
        {
            var grants = new[] {
                ("Gameplay.Unity", "references", "Unity.InputSystem Unity.RenderPipelines.Universal.Runtime"),
                ("Presentation", "references", "Unity.Cinemachine Unity.RenderPipelines.Universal.Runtime"),
                ("UI", "references", "Unity.Localization Unity.ResourceManager"),
                ("Editor", "references", "Unity.Localization Unity.ResourceManager glTFast"),
                ("Content Infrastructure Editor", "precompiledReferences", "Newtonsoft.Json.dll"),
                ("Tests.Core Tests.Editor", "references",
                    "Unity.PerformanceTesting UnityEngine.TestRunner UnityEditor.TestRunner"),
                ("Tests.PlayMode", "references", "Unity.PerformanceTesting UnityEngine.TestRunner"),
                ("Tests.EditMode", "references", "UnityEngine.TestRunner UnityEditor.TestRunner"),
                ("Tests.Core Tests.Editor Tests.PlayMode Tests.EditMode", "precompiledReferences",
                    "nunit.framework.dll")
            }.SelectMany(row => row.Item1.Split(' ').SelectMany(source => row.Item3.Split(' ')
                .Select(target => (Prefix + source, row.Item2, target)))).ToArray();
            foreach (var grant in grants)
            {
                var context = Fixture(Graph(new[] { (grant.Item1, "Internal") }), new[] { (grant.Item1, "Internal") });
                context.Graph[grant.Item1].references = Array.Empty<string>();
                context.External = grants;
                context.Guids.Add("external", new List<string> { grant.Item3 });
                SetExternal(context, grant.Item1, grant.Item2, grant.Item3);
                check(context);
                SetExternal(context, grant.Item1, grant.Item2, null);
                string other = grant.Item2 == "references" ? "precompiledReferences" : "references";
                RejectExternal(check, context, grant.Item1, (other, grant.Item3, "unauthorized"));
            }
            foreach (var sample in new[] { ("Presentation", "Unity.Localization"),
                ("Tests.PlayMode", "UnityEditor.TestRunner"), ("Tests.EditMode", "Unity.PerformanceTesting"),
                ("Tests.EditMode", "Unity.InputSystem"), ("UI", "Unity.Addressables"), ("UI", "Unknown") })
            foreach (string field in new[] { "references", "precompiledReferences" })
            {
                string source = Prefix + sample.Item1;
                var context = Fixture(Graph(new[] { (source, "Internal") }), new[] { (source, "Internal") });
                context.Graph[source].references = Array.Empty<string>();
                context.External = grants; context.Guids.Add("external", new List<string> { sample.Item2 });
                string reason = grants.Any(item => item.Item3 == sample.Item2) ? "unauthorized" : "unknown";
                RejectExternal(check, context, source, (field, sample.Item2, reason));
            }
        }
        private static void SetExternal(FoundationChecks.Context context, string source, string field, string value)
        {
            var refs = value == null ? Array.Empty<string>() : new[] { value };
            if (field == "references") context.Graph[source].references = refs;
            else context.Graph[source].precompiledReferences = refs;
        }

        private static void RejectExternal(Action<FoundationChecks.Context> check, FoundationChecks.Context context,
            string source, (string field, string reference, string reason) sample)
        {
            var (field, reference, reason) = sample;
            SetExternal(context, source, field, reference);
            try { check(context); }
            catch (InvalidDataException error) when (error.Message.Contains(source + ": " + field + ": " + reference)
                && error.Message.Contains(reason)) { return; }
            throw new InvalidDataException($"Expected rejection: {source}, {field}, {reference}, {reason}");
        }

        private static void ReferenceResolution_RejectsMissingAndAmbiguous(Action<FoundationChecks.Context> check)
        {
            ResolutionDiagnostics_AreEnforced(check);
            foreach (string field in new[] { "references", "precompiledReferences" })
            {
                var context = Fixture(Graph(new[] { ("A", "B") }), new[] { ("A", "B") });
                context.Graph["A"].references = Array.Empty<string>();
                context.External = new[] { ("A", field, "External") };
                context.Guids.Add("external", new List<string> { "External" });
                foreach (string reference in new[] { "External", "GUID:external" })
                {
                    SetReference(context, field, reference);
                    check(context);
                    context.External = new[] { ("Other", field, "External") };
                    RejectReference(check, context, field, (reference, "unauthorized"));
                    context.External = new[] { ("A", field, "External") };
                }
            }
            var internalContext = Fixture(Graph(new[] { ("A", "B") }), new[] { ("A", "B") });
            internalContext.Graph["A"].references = new[] { "GUID:B" };
            check(internalContext);
        }

        private static void ExternalReferences_DoNotCount(Action<FoundationChecks.Context> check)
        {
            foreach (var item in new[] { ("Movement", 4), ("Runs", 6), ("Gameplay.Unity", 10),
                ("Editor", 11), ("Composition", 11) })
            {
                string source = Prefix + item.Item1;
                var graph = ProductionGraph(item.Item1, item.Item2);
                var context = Fixture(graph, ProductionPolicy(item.Item1, item.Item2 + 1));
                context.External = new[] { (source, "references", "External") };
                context.Guids.Add("external", new List<string> { "External" });
                context.Graph[source].references = context.Graph[source].references.Append("External").ToArray();
                check(context);
                if (item.Item2 == 11) continue;
                context.Graph.Add("Extra", new FoundationChecks.AssemblyDefinition {
                    name = "Extra", references = Array.Empty<string>(), precompiledReferences = Array.Empty<string>(),
                    noEngineReferences = true });
                context.Guids.Add("Extra", new List<string> { "Extra" });
                context.Graph[source].references = context.Graph[source].references.Append("Extra").ToArray();
                context.Membership = ProductionPolicy(item.Item1, item.Item2).Where(e => e.Item2 != "Extra").ToArray();
                RejectContext(check, context, source, "missing policy membership");
                context.Membership = ProductionPolicy(item.Item1, item.Item2 + 1);
                RejectContext(check, context, source, "Exceeded direct dependency limit");
            }
        }

        private static void RejectContext(Action<FoundationChecks.Context> check, FoundationChecks.Context context,
            string source, string reason)
        {
            try { check(context); }
            catch (InvalidDataException error) when (error.Message.Contains(source) && error.Message.Contains(reason))
            { return; }
            throw new InvalidDataException($"Expected rejection: {source}, {reason}");
        }

        private static void ExternalReferences_StayOutsideDag(Action<FoundationChecks.Context> check)
        {
            var context = Fixture(Graph(new[] { ("A", "B") }), new[] { ("A", "B"), ("B", "A") });
            context.External = new[] { ("A", "references", "External") };
            context.Guids.Add("external", new List<string> { "External" });
            context.Graph["A"].references = new[] { "B", "External" };
            check(context);
            context.Graph["B"].references = new[] { "A" };
            RejectContext(check, context, "A", "Assembly cycle");
        }

        private static void PureAssemblies_RequireNoEngineReferences(Action<FoundationChecks.Context> check)
        {
            var context = Fixture(Graph(new[] { ("Sandspire.Content", "Internal") }),
                new[] { ("Sandspire.Content", "Internal") });
            context.External = new[] { ("Sandspire.Content", "precompiledReferences", "Newtonsoft.Json.dll") };
            context.Guids.Add("json", new List<string> { "Newtonsoft.Json.dll" });
            context.Graph["Sandspire.Content"].precompiledReferences = new[] { "Newtonsoft.Json.dll" };
            check(context);
            context.Graph["Sandspire.Content"].noEngineReferences = false;
            RejectContext(check, context, "Sandspire.Content", "noEngineReferences");
            context.Graph["Sandspire.Content"] = new FoundationChecks.AssemblyDefinition {
                name = "Sandspire.Content", references = new[] { "Internal" },
                precompiledReferences = new[] { "Newtonsoft.Json.dll" } };
            RejectContext(check, context, "Sandspire.Content", "noEngineReferences");
        }
        private static void SetReference(FoundationChecks.Context context, string field, string reference)
        {
            if (field == "references") context.Graph["A"].references = new[] { reference };
            else context.Graph["A"].precompiledReferences = new[] { reference };
        }
        private static void RejectReference(Action<FoundationChecks.Context> check, FoundationChecks.Context context,
            string field, (string reference, string reason) sample)
        {
            var (reference, reason) = sample;
            SetReference(context, field, reference);
            try { check(context); }
            catch (InvalidDataException error) when (error.Message.Contains("A: " + field + ": " + reference)
                && error.Message.Contains(reason)) { return; }
            throw new InvalidDataException($"Expected rejection: A, {field}, {reference}, {reason}");
        }

        private static void ProductionLimits_ArePreserved(Validator check)
        {
            foreach (var item in new[] { ("Movement", 4), ("Runs", 6), ("Presentation", 6), ("UI", 6),
                ("Infrastructure", 6), ("Gameplay.Unity", 10) })
            {
                var graph = ProductionGraph(item.Item1, item.Item2);
                var policy = ProductionPolicy(item.Item1, item.Item2 + 1);
                check(graph, policy);
                graph[Prefix + item.Item1] = graph[Prefix + item.Item1].Append("Extra").ToArray();
                graph["Extra"] = Array.Empty<string>();
                Reject(check, graph, policy, (Prefix + item.Item1, "Exceeded", "limit"));
            }
            foreach (string name in new[] { "Editor", "Composition" })
                check(ProductionGraph(name, 11), ProductionPolicy(name, 11));
            var unlisted = ProductionGraph("Movement", 1);
            Reject(check, unlisted, ProductionPolicy("Movement", 0),
                (Prefix + "Movement", "Dependency0", "missing policy membership"));
        }

        private static void ProductionToTest_IsRejected(Validator check)
        {
            foreach (string name in new[] { "Movement", "Editor", "Composition" })
            foreach (string target in new[] { "Tests.Core", "Tests.EditMode" })
            {
                var graph = Graph(Full(new[] { (name, target) }));
                Reject(check, graph, Array.Empty<(string, string)>(), (Prefix + name, Prefix + target,
                    "Production assembly references tests"));
            }
        }

        private static (string, string)[] ProductionPolicy(string source, int count)
        {
            var edges = Enumerable.Range(0, count).Select(i => (Prefix + source, "Dependency" + i)).ToList();
            edges.Add((Prefix + source, "Extra"));
            edges.Add((Prefix + source, Prefix + "Foundation"));
            edges.Add((Prefix + source, Prefix + "Contracts"));
            return edges.ToArray();
        }

        private static FoundationChecks.Context Fixture(Dictionary<string, string[]> graph, (string, string)[] policy)
        {
            var context = new FoundationChecks.Context { Membership = policy, Pure = new HashSet<string>(graph.Keys) };
            foreach (var item in graph)
            {
                context.Guids.Add(item.Key, new List<string> { item.Key });
                context.Graph.Add(item.Key, new FoundationChecks.AssemblyDefinition
                {
                    name = item.Key, references = item.Value, precompiledReferences = Array.Empty<string>(),
                    noEngineReferences = true
                });
            }
            return context;
        }

        private static Dictionary<string, string[]> ProductionGraph(string source, int count)
        {
            var edges = Enumerable.Range(0, count).Select(i => (Prefix + source, "Dependency" + i)).ToList();
            edges.Add((Prefix + source, Prefix + "Foundation"));
            edges.Add((Prefix + source, Prefix + "Contracts"));
            return Graph(edges.ToArray());
        }

        private static (string, string)[] Full((string, string)[] edges) =>
            edges.Select(edge => (Prefix + edge.Item1, Prefix + edge.Item2)).ToArray();

        private static Dictionary<string, string[]> Graph((string, string)[] edges)
        {
            var graph = new Dictionary<string, string[]>(StringComparer.Ordinal);
            foreach (var edge in edges)
            {
                if (!graph.ContainsKey(edge.Item1)) graph[edge.Item1] = Array.Empty<string>();
                if (!graph.ContainsKey(edge.Item2)) graph[edge.Item2] = Array.Empty<string>();
                graph[edge.Item1] = graph[edge.Item1].Append(edge.Item2).ToArray();
            }
            return graph;
        }

        private static void Reject(Validator check, Dictionary<string, string[]> graph, (string, string)[] policy,
            (string source, string target, string reason) expected)
        {
            try { check(graph, policy); }
            catch (InvalidDataException error) when (error.Message.Contains(expected.source)
                && error.Message.Contains(expected.target)
                && error.Message.Contains(expected.reason))
            { UnityEngine.Debug.Log("Membership or graph rejection: " + error.Message); return; }
            throw new InvalidDataException(
                $"Expected rejection: {expected.source}, {expected.target}, {expected.reason}");
        }
    }
}
