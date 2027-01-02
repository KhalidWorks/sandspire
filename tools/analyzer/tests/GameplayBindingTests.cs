using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Sandspire.Analyzer;
static class GameplayBindingTests
{
    const string Source = """
        using System;
        using System.Collections.Generic;
        using UnityEngine;
        using UnityEngine.SceneManagement;
        class Adapter
        {
            readonly Func<(Rect Area, int Width)> screen;
            Adapter(Func<(Rect Area, int Width)> read) =>
                screen = read ?? (() => (Screen.safeArea, Screen.width));
            float Read(Scene scene, Vector3 origin)
            {
                var physics = scene.GetPhysicsScene();
                return physics.IsValid() ? (Vector3.up - origin).sqrMagnitude : screen().Area.center.x;
            }
        }
        """;
    const string ColliderSource = """
        using UnityEngine;
        using UnityEngine.SceneManagement;
        class FrozenGeometry
        {
            Vector3 Corner(BoxCollider box) =>
                box.transform.TransformPoint(box.center + box.size * Mathf.Max(0f, 0.5f));
            void Capture(Collider copy, Collider source)
            {
                var pose = source.transform;
                copy.transform.SetPositionAndRotation(pose.position, pose.rotation);
                copy.transform.localScale = pose.lossyScale;
            }
            void Reset((Vector3 Entry, bool Hit)[] targets)
            { ref var target = ref targets[0]; target.Entry = Vector3.zero; }
            int Query(Scene scene, PhysicsScene physics, RaycastHit[] hits) =>
                scene.rootCount == 0 && physics != Physics.defaultPhysicsScene
                    ? physics.Raycast(Vector3.zero, Vector3.up, hits, 1f, 1, QueryTriggerInteraction.Ignore) : 0;
            Collider Copy(Collider source, Scene scene)
            {
                if (source is not (BoxCollider or SphereCollider or CapsuleCollider or MeshCollider)) return null;
                var proxy = new GameObject("probe");
                SceneManager.MoveGameObjectToScene(proxy, scene);
                switch (source)
                {
                    case BoxCollider box:
                        var b = proxy.AddComponent<BoxCollider>();
                        (b.center, b.size) = (box.center, box.size); return b;
                    case SphereCollider sphere:
                        var s = proxy.AddComponent<SphereCollider>();
                        (s.center, s.radius) = (sphere.center, sphere.radius); return s;
                    case CapsuleCollider capsule:
                        var c = proxy.AddComponent<CapsuleCollider>();
                        (c.center, c.radius, c.height, c.direction) =
                            (capsule.center, capsule.radius, capsule.height, capsule.direction); return c;
                    default:
                        var mesh = (MeshCollider)source; var m = proxy.AddComponent<MeshCollider>();
                        (m.convex, m.sharedMesh) = (mesh.convex, mesh.sharedMesh); return m;
                }
            }
        }
        """;
    static readonly (string Source, string Rule, string Text)[] Cases =
    [
        (Source.Replace("Vector3 origin", "Vectro3 origin"), "DET901", "Vectro3"),
        (Source.Replace("Vector3 origin", "MissingProjectType origin"), "DET901", "MissingProjectType"),
        (Source.Replace("Area.center", "Area.centre"), "DET901", "centre"),
        (Source.Replace("physics.IsValid()", "physics.IsValid(1)"), "DET901", "CS1501"),
        (Source.Replace("Vector3.up", """new Vector3(0, 0, "bad")"""), "DET901", "CS1503"),
        (Source.Replace("Vector3.up", "new Vector3(UnityEngine.Random.Range(0, 1), 0, 0)"), "DET001",
            "UnityEngine.Random"),
        (Source.Replace("Vector3.up", "new Vector3(DateTime.UtcNow.Second, 0, 0)"), "DET001",
            "System.DateTime.UtcNow"),
        (Source.Replace("(Vector3.up - origin).sqrMagnitude", "origin.GetHashCode()"), "DET002", "hashing"),
        (Source + "class Bag { void M(Dictionary<Vector3,int> x) { foreach (var p in x) { } } }",
            "DET003", "enumeration"),
        (Source + "class Dispatch { void M(dynamic x, Vector3 v) { x.Run(v); } }",
            "DET900", "dynamic dispatch"),
    ];
    const string Refs = "SANDSPIRE_ANALYZER_REFERENCES";
    const string Stage = "SANDSPIRE_NEWTONSOFT_REFERENCE", Hosted = "GITHUB_ACTIONS";
    const string Content = "Sandspire.Content", Gameplay = "Sandspire.Gameplay.Unity";
    const string Json = """
        class Reader {
            static Newtonsoft.Json.Reader Open() => new();
            bool Read() { var reader = Open(); return reader.Read(); }
        }
        """;
    internal static void Run(string root)
    {
        Directory.CreateDirectory(Path.Combine(root, "Assets"));
        string[] settings = [Refs, Stage, Hosted];
        var saved = settings.Select(Environment.GetEnvironmentVariable).ToArray();
        try
        {
            var json = Emit(root, "Newtonsoft.Json",
                "namespace Newtonsoft.Json { public class Reader { public bool Read() => true; } }");
            Environment.SetEnvironmentVariable(Stage, json);
            Environment.SetEnvironmentVariable(Refs, null);
            Environment.SetEnvironmentVariable(Hosted, "true");
            StagedNewtonsoft_BindsBothCompilations(root);
            Environment.SetEnvironmentVariable(Refs, json);
            HostedGameplay_ReportsUnityDeferrals(root);
            ColliderBinding(root);
            InvalidBinding_RemainsFatal(root, json);
        }
        finally
        {
            for (int i = 0; i < settings.Length; i++)
                Environment.SetEnvironmentVariable(settings[i], saved[i]);
        }
    }
    static void StagedNewtonsoft_BindsBothCompilations(string root)
    {
        Expect(root, Content, Json, (0, "Analyzer: PASS"));
        Expect(root, Gameplay, Json,
            (1, "Assets/Adapter.cs:3: Sandspire.Gameplay.Unity: Newtonsoft.Json: API forbidden"));
    }
    static void HostedGameplay_ReportsUnityDeferrals(string root)
    {
        var (exit, output) = Analyze(root, Gameplay, "#line 200\n" + Source);
        var deferred = output.Split('\n').Where(line => line.Contains(": DET902 ")).ToArray();
        Tests.Check(exit == 0 && deferred.All(line => Regex.IsMatch(line,
            @"^Assets/Adapter\.cs:(?:[4-9]|1[0-4]): DET902 CS\d{4} requires Unity metadata: .+")) &&
            deferred.Any(line => line.StartsWith("Assets/Adapter.cs:10: DET902 CS0019 ")) &&
            output.Split('\n').Any(line => line.TrimEnd() ==
                $"Analyzer: {deferred.Length} diagnostics require Unity metadata"), output);
    }
    static void ColliderBinding(string root)
    {
        var (exit, output) = Analyze(root, Gameplay, ColliderSource);
        Tests.Check(exit == 0 && output.Contains(": DET902 ") && !output.Contains(": DET901 "), output);
        foreach (var (from, to, reason) in new[]
        {
            ("BoxCollider box) =>", "BoxColliderr box) =>", "BoxColliderr"),
            ("box.center +", "box.centre +", "centre"),
            ("Copy(Collider source", "Copy(object source", "requires pinned references"),
            ("ref targets[0]", """ref targets["bad"]""", "CS0029"),
            ("TransformPoint(", "TransformVector(", "TransformVector"),
            ("pose.rotation);", "pose.position);", "CS1503"),
            ("localScale = pose.lossyScale", "lossyScale = pose.localScale", "CS0200"),
            ("scene.rootCount", "scene.RootCount", "RootCount"),
            ("1f, 1, QueryTriggerInteraction.Ignore", "1f, 1, true", "CS1503"),
            ("AddComponent<MeshCollider>()", "AddComponent<Mesh>()", "CS0311"),
            ("capsule.direction);", "capsule.height);", "CS0029"),
            ("Mathf.Max(0f, 0.5f)", "Mathf.Max(0f, 0.5f, 1f)", "CS1501"),
        })
        {
            var (invalidExit, invalidOutput) = Analyze(root, Gameplay, ColliderSource.Replace(from, to));
            Tests.Check(invalidExit == 1 && invalidOutput.Split('\n')
                .Any(line => line.Contains(": DET901 ") && line.Contains(reason)), invalidOutput);
        }
    }
    static void InvalidBinding_RemainsFatal(string root, string json)
    {
        foreach (var (source, rule, reason) in Cases)
        {
            var (exit, output) = Analyze(root, Gameplay, source);
            Tests.Check(exit == (rule == "DET900" ? 0 : 1) && output.Split('\n').Any(line =>
                line.StartsWith("Assets/Adapter.cs:") && line.Contains(": " + rule + " ") &&
                line.Contains(reason)), output);
        }
        Expect(root, Content, "using UnityEngine; class C { float Read() => Time.deltaTime; }", (1, ": DET901 "));
        Environment.SetEnvironmentVariable(Hosted, null);
        Expect(root, Gameplay, Source, (1, ": DET901 "));
        Environment.SetEnvironmentVariable(Hosted, "true");
        InvalidReferences(root, json);
    }
    static void InvalidReferences(string root, string json)
    {
        var engine = Emit(root, "UnityEngine.CoreModule", "namespace UnityEngine { public class Anchor {} }");
        foreach (var (refs, owner, source, exit, finding) in new[]
        {
            (engine + Path.PathSeparator + json, Gameplay, Source, 1, ": DET901 "),
            (engine + Path.PathSeparator + json, Gameplay, "class C { UnityEngine.Anchor Value; }", 0,
                "Analyzer: PASS"),
            ("", Content, Json, 1, ": DET901 "),
            (json, Content, Json, 0, "Analyzer: PASS"),
            ("relative.dll", Content, Json, 2, "absolute DLL paths"),
            (json + Path.PathSeparator, Content, Json, 2, "absolute DLL paths"),
        })
        {
            Environment.SetEnvironmentVariable(Refs, refs);
            Expect(root, owner, source, (exit, finding));
        }
        Environment.SetEnvironmentVariable(Refs, null);
        var bad = Path.Combine(root, "Assets", "Newtonsoft.Json.dll");
        foreach (var stage in new[] { "Newtonsoft.Json.dll", bad, bad })
        {
            Environment.SetEnvironmentVariable(Stage, stage);
            Expect(root, Content, "class C {}", (2, "Analyzer error"));
            File.WriteAllText(bad, "not metadata");
        }
    }
    static string Emit(string root, string name, string source)
    {
        var file = Path.Combine(root, name + ".dll");
        var compilation = CSharpCompilation.Create(name, [CSharpSyntaxTree.ParseText(source)],
            Determinism.RuntimeReferences(), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var result = compilation.Emit(file);
        Tests.Check(result.Success, string.Join("\n", result.Diagnostics));
        return file;
    }
    static (int, string) Analyze(string root, string owner, string source)
    {
        File.WriteAllText(Path.Combine(root, "Assets", "Adapter.asmdef"), $$"""{"name":"{{owner}}"}""");
        File.WriteAllText(Path.Combine(root, "Assets", "Adapter.cs"), source);
        return Tests.Run("dotnet", $"\"{Path.Combine(AppContext.BaseDirectory, "Analyzer.dll")}\" \"{root}\"", root);
    }
    static void Expect(string root, string owner, string source, (int Exit, string Finding) expected)
    {
        var (exit, output) = Analyze(root, owner, source);
        Tests.Check(exit == expected.Exit && output.Contains(expected.Finding) &&
            !output.Contains(": DET902 "), output);
    }
}
