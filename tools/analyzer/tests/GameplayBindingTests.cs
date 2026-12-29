using System.IO;
using System.Linq;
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

    static readonly (string Source, string Rule, string Text)[] Cases =
    [
        (Source.Replace("Vector3 origin", "Vectro3 origin"), "DET901", "Vectro3"),
        (Source.Replace("Vector3 origin", "MissingProjectType origin"), "DET901", "MissingProjectType"),
        (Source.Replace("Area.center", "Area.centre"), "DET901", "centre"),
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

    internal static void Run(string root)
    {
        var assets = Path.Combine(root, "Assets");
        Directory.CreateDirectory(assets);
        var owner = Path.Combine(assets, "Adapter.asmdef");
        var file = Path.Combine(assets, "Adapter.cs");
        File.WriteAllText(owner, """{"name":"Sandspire.Gameplay.Unity"}""");
        var references = Determinism.RuntimeReferences().ToArray();

        Determinism.Diagnostic[] Check(string source)
        {
            File.WriteAllText(file, source);
            return Determinism.Check(root, [file], references, allowMissingUnity: true).ToArray();
        }

        var valid = Check(Source);
        Tests.Check(valid.Any(d => d.Rule == "DET902" && d.Message.StartsWith("CS0019")) &&
            valid.All(d => d.Rule == "DET902"),
            "Expected only covered deferrals.\n" + string.Join("\n", valid.AsEnumerable()));
        foreach (var (source, rule, text) in Cases)
        {
            var findings = Check(source);
            Tests.Check(findings.Any(d => d.Rule == rule && d.Message.Contains(text)),
                $"Expected {rule} {text}.\n" + string.Join("\n", findings.AsEnumerable()));
        }

        File.WriteAllText(owner, """{"name":"Sandspire.Content"}""");
        var strict = Check("using UnityEngine; class C { float Read() => Time.deltaTime; }");
        Tests.Check(strict.Any(d => d.Rule == "DET901") && strict.All(d => d.Rule != "DET902"),
            "Expected a strict Pure owner.\n" + string.Join("\n", strict.AsEnumerable()));
    }
}
