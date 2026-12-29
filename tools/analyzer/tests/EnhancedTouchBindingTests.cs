using System;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Sandspire.Analyzer;

sealed class EnhancedTouchBindingTests(Action<bool, string> check)
{
    const string Owner = "Sandspire.Gameplay.Unity";
    const string SourcePath = "Assets/Adapter/Adapter.cs";
    const string Actions = "GITHUB_ACTIONS";
    const string References = "SANDSPIRE_ANALYZER_REFERENCES";
    const string Adapter = """
        using UnityEngine.InputSystem.EnhancedTouch;
        using Phase = UnityEngine.InputSystem.TouchPhase;
        namespace Sandspire.Gameplay.Unity
        {
            internal static class Adapter
            {
                static void Start()
                {
                    EnhancedTouchSupport.Enable();
                    Touch.onFingerDown += OnFinger;
                    Touch.onFingerMove += OnFinger;
                    Touch.onFingerUp += OnFinger;
                    var touches = Touch.activeTouches;
                    if (touches.Count > 0) _ = touches[0].touchId;
                    foreach (var touch in touches) _ = touch.screenPosition;
                }
                static void Stop()
                {
                    Touch.onFingerDown -= OnFinger;
                    Touch.onFingerMove -= OnFinger;
                    Touch.onFingerUp -= OnFinger;
                    EnhancedTouchSupport.Disable();
                }
                static void OnFinger(Finger finger)
                {
                    _ = finger.index;
                    var touch = finger.currentTouch;
                    if (touch.phase == Phase.Canceled) _ = touch.startScreenPosition;
                }
            }
        }
        """;
    internal void EnhancedTouchBinding(string root)
    {
        var savedActions = Environment.GetEnvironmentVariable(Actions);
        var savedReferences = Environment.GetEnvironmentVariable(References);
        var source = Path.Combine(root, SourcePath);
        var owner = Path.Combine(root, "Assets/Owner/Owner.asmdef");
        Directory.CreateDirectory(Path.GetDirectoryName(source)!);
        Directory.CreateDirectory(Path.GetDirectoryName(owner)!);
        File.WriteAllText(owner, "{\"name\":\"" + Owner + "\"}");
        File.WriteAllText(Path.ChangeExtension(source, ".asmref"), "{\"reference\":\"" + Owner + "\"}");
        try
        {
            Environment.SetEnvironmentVariable(Actions, "true");
            Environment.SetEnvironmentVariable(References, "");
            ReducedCases(root);
            ReferenceCases(root);
            Environment.SetEnvironmentVariable(References, "");
            File.WriteAllText(owner, "{\"name\":\"Sandspire.Foundation\"}");
            File.WriteAllText(Path.ChangeExtension(source, ".asmref"), "{\"reference\":\"Sandspire.Foundation\"}");
            var (exit, output) = Run(root);
            check(exit == 1 && output.Contains($"{SourcePath}:1: DET901 The type or namespace name"), output);
            check(!output.Contains("DET902") && output.Contains("UnityEngine.InputSystem: API forbidden"),
                output);
        }
        finally
        {
            Environment.SetEnvironmentVariable(Actions, savedActions);
            Environment.SetEnvironmentVariable(References, savedReferences);
        }
    }
    void ReducedCases(string root)
    {
        Write(root, Adapter.Replace("        EnhancedTouchSupport.Enable();",
            "#line 900\n        EnhancedTouchSupport.Enable();\n#line default"));
        var (exit, output) = Run(root);
        var lines = output.Split('\n').Where(line => line.StartsWith(SourcePath + ":", StringComparison.Ordinal));
        check(exit == 0 && lines.Count() == 12 && lines.All(line => line.Contains(": DET902 ")), output);
        check(output.Contains($"{SourcePath}:10: DET902 CS0103"), output);
        check(output.Contains($"{SourcePath}:1: DET902 CS0246"), output);
        CheckFatal(root, Adapter.Replace("touches.Count", "touches.Unknown"), "14: DET901 CS1061");
        CheckFatal(root, Adapter.Replace("OnFinger(Finger", "OnFinger(int"), "10: DET901 CS0123");
        CheckFatal(root, Adapter.Replace("_ = finger.index;", "_ = Missing;"), "26: DET901 CS0103");
        CheckFatal(root, Adapter.Replace("EnhancedTouchSupport.Enable();",
            "EnhancedTouchSupport.Enable(); _ = UnityEngine.Random.Range(0, 1);"), "9: DET001 forbidden API");
        Write(root, Adapter);
        var foreign = Path.Combine(root, "Assets/Foreign.cs");
        File.WriteAllText(foreign, "using UnityEngine.InputSystem.EnhancedTouch;");
        (exit, output) = Run(root);
        check(exit == 1 && output.Contains("Assets/Foreign.cs:1: Assembly-CSharp: UnityEngine.InputSystem")
            && !output.Contains("DET901"), output);
        File.Delete(foreign);
    }
    void ReferenceCases(string root)
    {
        Environment.SetEnvironmentVariable(Actions, null);
        CheckFatal(root, Adapter, "1: DET901 The type or namespace name", deferred: false);
        Environment.SetEnvironmentVariable(Actions, "true");
        var engine = Emit(root, "UnityEngine.CoreModule", "namespace UnityEngine { public struct Vector2 {} }");
        var input = Emit(root, "Unity.InputSystem", """
            namespace UnityEngine.InputSystem.EnhancedTouch
            {
                public static class Marker { public static Vector2 position => default; }
            }
            """, MetadataReference.CreateFromFile(engine));
        Environment.SetEnvironmentVariable(References, engine);
        CheckFatal(root, Adapter, "1: DET901 The type or namespace name", deferred: false);
        const string marker = "class C { void Read() { _ = UnityEngine.InputSystem.EnhancedTouch.Marker.position; } }";
        Environment.SetEnvironmentVariable(References, input);
        CheckFatal(root, marker, "1: DET901 The type 'Vector2' is defined", deferred: false);
        Environment.SetEnvironmentVariable(References, string.Join(Path.PathSeparator, engine, input));
        Write(root, marker);
        var (exit, output) = Run(root);
        check(exit == 0 && !output.Contains("DET90"), output);
        Environment.SetEnvironmentVariable(References, engine + Path.PathSeparator);
        (exit, output) = Run(root);
        check(exit == 2 && output.Contains("Analyzer error:"), output);
        Write(root, Adapter);
    }
    string Emit(string root, string name, string source, params MetadataReference[] references)
    {
        var path = Path.Combine(root, name + ".dll");
        var compilation = CSharpCompilation.Create(name, [CSharpSyntaxTree.ParseText(source)],
            Determinism.RuntimeReferences().Concat(references),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var result = compilation.Emit(path);
        check(result.Success, string.Join("\n", result.Diagnostics));
        return path;
    }
    void CheckFatal(string root, string source, string diagnostic, bool deferred = true)
    {
        Write(root, source);
        var (exit, output) = Run(root);
        check(exit == 1 && output.Contains(SourcePath + ":" + diagnostic), output);
        check(output.Contains("DET902") == deferred, output);
    }
    static void Write(string root, string source) => File.WriteAllText(Path.Combine(root, SourcePath), source);
    static (int, string) Run(string root) => Tests.Run("dotnet",
        $"\"{Path.Combine(AppContext.BaseDirectory, "Analyzer.dll")}\" \"{root}\"", root);
}
