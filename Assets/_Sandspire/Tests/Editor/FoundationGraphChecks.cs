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
        }

        private static void BaselineEdges_MatchPythonMembership(Validator check)
        {
            var edges = new[] { ("Tests.Core", "Foundation"), ("Tests.PlayMode", "Foundation"),
                ("Tests.PlayMode", "Gameplay.Unity"), ("Tests.Editor", "Foundation"), ("Tests.Editor", "Editor") };
            var policy = Full(edges);
            var graph = Graph(Full(new[] { ("Tests.Core", "Foundation"), ("Tests.PlayMode", "Foundation"),
                ("Tests.PlayMode", "Gameplay.Unity"), ("Tests.Editor", "Foundation"), ("Tests.Editor", "Editor") }));
            check(graph, policy);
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
            graph[Prefix + "Tests.Core"][2] = Prefix + "Content";
            Reject(check, graph, policy, (Prefix + "Tests.Core", Prefix + "Content", "missing policy membership"));
        }

        private static void FoundationAndContracts_RequireMembership(Validator check)
        {
            var policy = Full(new[] { ("Tests.Core", "Foundation"), ("Tests.Core", "Contracts") });
            var graph = Graph(Full(new[] { ("Tests.Core", "Foundation"), ("Tests.Core", "Contracts") }));
            check(graph, policy);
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
                && error.Message.Contains(expected.reason)) { return; }
            throw new InvalidDataException(
                $"Expected rejection: {expected.source}, {expected.target}, {expected.reason}");
        }
    }
}
