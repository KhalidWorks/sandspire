using System;
using System.IO;
using System.Linq;
using Sandspire.Analyzer;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

static class PackageNamespaceTests
{
    const string ConditionalSource = """
        #if UNITY_ANDROID && !UNITY_EDITOR
        using Firebase.Analytics;
        #if INNER
        using UnityEngine.Purchasing;
        #else
        using Unity.Services.LevelPlay;
        #endif
        #elif UNITY_IOS
        using DG.Tweening;
        #else
        using Cysharp.Threading.Tasks;
        #endif
        using Newtonsoft.Json;
        """;

    static readonly string[] Expected = {
        "Assets/A.cs:1: Assembly-CSharp: DG.Tweening: API forbidden",
        "Assets/A.cs:2: Assembly-CSharp: Cysharp.Threading.Tasks: API forbidden",
        "Assets/A.cs:2: Assembly-CSharp: UnityEngine.Purchasing: direct API deferred until P7",
        "Assets/A.cs:6: Assembly-CSharp: Firebase: direct API deferred until P7",
        "Assets/A.cs:6: Assembly-CSharp: Newtonsoft.Json: API forbidden for this assembly",
        "Assets/A.cs:6: Assembly-CSharp: Unity.Services.LevelPlay: direct API deferred until P7",
        "Assets/Editor/A.cs:1: Editor: UnityEngine.UIElements: API forbidden for this assembly",
        "Assets/Game/Conditional.cs:2: Sandspire.Gameplay.Unity: Firebase: direct API deferred until P7",
        "Assets/Game/Conditional.cs:4: Sandspire.Gameplay.Unity: UnityEngine.Purchasing: direct API deferred until P7",
        "Assets/Game/Conditional.cs:6: Sandspire.Gameplay.Unity: Unity.Services.LevelPlay: " +
            "direct API deferred until P7",
        "Assets/Game/Conditional.cs:9: Sandspire.Gameplay.Unity: DG.Tweening: API forbidden",
        "Assets/Game/Conditional.cs:11: Sandspire.Gameplay.Unity: Cysharp.Threading.Tasks: API forbidden",
        "Assets/Game/Conditional.cs:13: Sandspire.Gameplay.Unity: Newtonsoft.Json: API forbidden for this assembly",
        "Assets/Game/Guid/A.cs:1: Sandspire.Presentation: UnityEngine.InputSystem: API forbidden for this assembly",
        "Assets/Game/Name/A.cs:1: Sandspire.Editor: UnityEngine.AddressableAssets: direct API deferred until P3",
        "Assets/Game/Near/A.cs:1: Sandspire.Presentation: UnityEngine.InputSystem: API forbidden for this assembly",
        "Assets/Infra/A.cs:3: Sandspire.Infrastructure: UnityEngine.AddressableAssets: " +
            "direct API deferred until P3",
        "Packages/Sample/A.cs:1: Assembly-CSharp: Firebase: direct API deferred until P7"
    };
    public static void Run(string root)
    {
        PreservesPackageSourceCoverage(Path.Combine(root, "coverage"));
        BindsRestrictedSymbols(Path.Combine(root, "binding"));
        AcceptsOnlyCurrentLegacyUses(Path.Combine(root, "legacy"));
        PreservesOnlyMovedNamespaces(Path.Combine(root, "boundaries"));
    }

    static void PreservesPackageSourceCoverage(string root)
    {
        (string Path, string Text)[] sources = {
            ("Assets/Game/Game.asmdef", """{"name":"Sandspire.Gameplay.Unity"}"""),
            ("Assets/Game/Near/Near.asmdef", """{"name":"Sandspire.Presentation"}"""),
            ("Assets/Game/Near/Near.asmdef.meta", "guid: abc123\n"),
            ("Assets/Game/Guid/Ref.asmref", """{"reference":"GUID:abc123"}"""),
            ("Assets/Game/Name/Ref.asmref", """{"reference":"Sandspire.Editor"}"""),
            ("Assets/EditorTools/Tools.asmdef", """{"name":"Sandspire.Editor"}"""),
            ("dependency-allowlist.json", """
                {"packages": {
                    "com.sandspire.sample": {"source":"embedded","folder":"Sample","version":"1.0.0"},
                    "com.sandspire.invalid": {"source":"embedded","folder":"External","version":"1.0.0"}
                }}
                """),
            ("Packages/Sample/package.json", """{"name":"com.sandspire.sample","version":"1.0.0"}"""),
            ("Packages/External/package.json", """{"name":"com.vendor.external"}"""),
            ("Packages/Sample/A.cs", "using Firebase;"),
            ("Packages/External/A.cs", "using Firebase;"),
            ("Library/PackageCache/Sample/A.cs", "using Firebase;"),
            ("Assets/Game/Guid/A.cs", "using UnityEngine.InputSystem;"),
            ("Assets/Game/Near/A.cs", "global using global::UnityEngine.InputSystem; using Unity.Cinemachine;"),
            ("Assets/Game/A.cs", "using UnityEngine.InputSystem.EnhancedTouch;"),
            ("Assets/Game/Conditional.cs", ConditionalSource),
            ("Assets/Game/Name/A.cs", "using UnityEngine.UIElements; using Newtonsoft.Json; " +
                "using UnityEngine.AddressableAssets;"),
            ("Assets/Editor/A.cs", "using UnityEngine.UIElements;"),
            ("Assets/Infra/Infra.asmdef", """{"name":"Sandspire.Infrastructure"}"""),
            ("Assets/Infra/A.cs", "class C { void Load() {\n#if UNITY_ANDROID && !UNITY_EDITOR\n" +
                "global::UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<object>(\"key\");\n#endif\n} }"),
            ("Assets/A.cs", "using static global::DG.Tweening.DOTween;\n" +
                "using A = Cysharp.Threading.Tasks.UniTask; using UnityEngine.Purchasing;\n" +
                "// using Firebase;\nusing UnityEngine.InputSystemExtras;\n#line 200\n" +
                "class C { global::Newtonsoft.Json.Linq.JObject value; string text = \"Unity.Services.LevelPlay\"; " +
                "void M() { global::Unity.Services.LevelPlay.Init(); Firebase.Analytics.Log(); } }"),
        };
        var files = Array.ConvertAll(sources, source => Write(root, source.Path, source.Text));
        var actual = PackageNamespaces.Check(root, files);
        Tests.Check(actual.Select(d => d.ToString()).SequenceEqual(Expected), string.Join("\n", actual));
        Tests.Check(actual.SequenceEqual(PackageNamespaces.Check(root, files.Reverse())), "Unstable result order");
    }

    static void BindsRestrictedSymbols(string root)
    {
        var api = CSharpSyntaxTree.ParseText("""
            namespace UnityEngine.InputSystem {
                public class Mouse { public static Mouse Current => null; public int Button => 0; }
            }
            namespace UnityEngine.AddressableAssets { public class Asset {} }
            """);
        var runtime = Determinism.RuntimeReferences().ToArray();
        var stub = CSharpCompilation.Create("PackageFixtures", [api], runtime,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var stream = new MemoryStream();
        var emit = stub.Emit(stream);
        Tests.Check(emit.Success, string.Join("\n", emit.Diagnostics));
        var references = runtime.Append(MetadataReference.CreateFromImage(stream.ToArray())).ToArray();
        Write(root, "Assets/Game/Game.asmdef", """{"name":"Sandspire.Gameplay.Unity"}""");
        Write(root, "Assets/Infra/Infra.asmdef", """{"name":"Sandspire.Infrastructure"}""");
        var files = new[] {
            Write(root, "Assets/Imports.cs", """
                global using UnityEngine.InputSystem;
                global using Alias = UnityEngine.InputSystem.Mouse;
                global using static UnityEngine.InputSystem.Mouse;
                """),
            Write(root, "Assets/Uses.cs", """
                class Uses {
                    Mouse ordinary;
                    Alias aliased;
                    int Static() => Current.Button;
                    int Inferred() { var mouse = Mouse.Current; return mouse.Button; }
                }
                """),
            Write(root, "Assets/Local.cs", "namespace Local { class Mouse {} class C { Mouse local; } }"),
            Write(root, "Assets/Game/Uses.cs", "using UnityEngine.InputSystem; class C { Mouse allowed; }"),
            Write(root, "Assets/Infra/Uses.cs", """
                #if UNITY_ANDROID
                using UnityEngine.AddressableAssets;
                class C { Asset deferred; }
                #endif
                """)
        };
        var actual = PackageNamespaces.Check(root, files, references);
        Tests.Check(actual.Where(d => d.Path == "Assets/Uses.cs").Select(d => d.Line)
            .SequenceEqual(new[] { 2, 3, 4, 5, 5 }), string.Join("\n", actual));
        Tests.Check(actual.Count(d => d.Path == "Assets/Imports.cs") == 3, "global imports");
        Tests.Check(actual.Where(d => d.Path.StartsWith("Assets/Infra/", StringComparison.Ordinal))
            .Select(d => (d.Line, d.Reason)).SequenceEqual(new[] {
                (2, "direct API deferred until P3"), (3, "direct API deferred until P3") }), "phase and branch");
        Tests.Check(actual.Count == 10, string.Join("\n", actual));
        Tests.Check(actual.SequenceEqual(PackageNamespaces.Check(root, files.Reverse(), references)),
            "unstable bound diagnostics");
    }

    static void AcceptsOnlyCurrentLegacyUses(string root)
    {
        LegacyMutations(Path.Combine(root, "camera"), "Assets/Editor/ProjectSetup.cs", [
            ("class ProjectSetup", "class ProjectSetupCopy"),
            ("void BuildAll()", "void BuildOther()"),
            ("CinemachineBrain", "CinemachineCamera"),
            ("using Unity.Cinemachine;", "using static Unity.Cinemachine.LensSettings;"),
            ("vcam.Lens = lens;", "vcam.Lens = lens; vcam.Lens = lens;"),
            ("pc.Composition = comp;", "pc.Composition = comp; pc.Damping = default;")
        ]);
        LegacyMutations(Path.Combine(root, "input"), "Assets/Scripts/HeroController.cs", [
            ("class HeroController", "class OtherController"),
            ("void OnEnable()", "void OnDisable()"),
            ("void OnEnable()", "void Extra() { EnhancedTouchSupport.Enable(); } void OnEnable()"),
            ("EnhancedTouchSupport.Enable()", "EnhancedTouchSupport.Disable()"),
            ("ETouch = UnityEngine.InputSystem.EnhancedTouch.Touch;", "ETouch = UnityEngine.InputSystem.Mouse;"),
            ("var mouse = Mouse.current;", "var mouse = Mouse.current; var another = Mouse.current;"),
            ("t.startScreenPosition", "t.screenPosition"),
            ("using UnityEngine.InputSystem;", "using UnityEngine.InputSystem; using UnityEngine.InputSystem;")
        ]);
    }

    static void LegacyMutations(string root, string path, (string Before, string After)[] mutations)
    {
        string original = File.ReadAllText(path);
        var references = Determinism.RuntimeReferences().ToArray();
        int Count(string target, string source) =>
            PackageNamespaces.Check(root, [Write(root, target, source)], references).Count;
        Tests.Check(Count(path, original) == 0, "current legacy source: " + path);
        Tests.Check(Count("Assets/Copy/" + path[7..], original) > 0, "copied path: " + path);
        foreach (var (before, after) in mutations)
        {
            Tests.Check(original.Contains(before, StringComparison.Ordinal), "stale fixture: " + before);
            Tests.Check(Count(path, original.Replace(before, after, StringComparison.Ordinal)) > 0,
                "legacy mutation: " + after);
        }

        Write(root, Path.GetDirectoryName(path)! + "/Owner.asmdef", """{"name":"Other"}""");
        Tests.Check(Count(path, original) > 0, "changed owner: " + path);
    }

    static void PreservesOnlyMovedNamespaces(string root)
    {
        const string folder = "Assets/_Sandspire/Runtime/Gameplay.Unity/Build/";
        const string source = "namespace Sandspire.Infrastructure { class BuildShaLogger {} }";
        string owner = Write(root, folder + "Owner.asmdef", """{"name":"Sandspire.Gameplay.Unity"}""");
        int Count(string path, string code) => Boundaries.Check(root, [Write(root, path, code)]).Count;
        string path = folder + "BuildShaLogger.cs";
        Tests.Check(Count(path, source) == 0, "preserved BuildShaLogger namespace");
        Tests.Check(Count(path, source.Replace("Infrastructure", "Core")) == 1, "wrong namespace");
        Tests.Check(Count(path, source.Replace("BuildShaLogger", "NewType")) == 1, "wrong type");
        Tests.Check(Count(folder + "Copy.cs", source) == 1, "wrong path");
        File.WriteAllText(owner, """{"name":"Sandspire.Foundation"}""");
        Tests.Check(Count(path, source) == 1, "wrong assembly");
    }

    static string Write(string root, string path, string text)
    {
        string file = Path.Combine(root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
        return file;
    }
}
