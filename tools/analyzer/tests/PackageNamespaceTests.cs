using System;
using System.IO;
using System.Linq;
using Sandspire.Analyzer;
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
        Binding(Path.Combine(root, "binding"));
    }

    static void Binding(string root)
    {
        var api = CSharpSyntaxTree.ParseText("""
            namespace UnityEngine.InputSystem { public class Mouse { public static Mouse current; } }
            namespace Unity.Cinemachine { public class CinemachineBrain {} }
            """);
        var files = new[]
        {
            Write(root, "Assets/Globals.cs", "global using UnityEngine.InputSystem;"),
            Write(root, "Assets/Use.cs", """
                using static UnityEngine.InputSystem.Mouse;
                using Device = UnityEngine.InputSystem.Mouse;
                using Input = UnityEngine.InputSystem;
                class Uses { Mouse a; Device b; Input::Mouse c; object d = current; }
                class Local { class Mouse {} Mouse a; object current; object M() => current; }
                """),
            Write(root, "Assets/Editor/Scope.cs", """
                namespace Limited { using UnityEngine.InputSystem; class Uses { Mouse a; } }
                namespace Outside { class Uses { Mouse a; } }
                """),
            Write(root, "Assets/Game/Game.asmdef", """{"name":"Sandspire.Gameplay.Unity"}"""),
            Write(root, "Assets/Game/Use.cs", "using UnityEngine.InputSystem; class Uses { Mouse a; }"),
            Write(root, "Assets/Other/Other.asmdef", """{"name":"Other"}"""),
            Write(root, "Assets/Other/Use.cs", "class Uses { Mouse a; }"),
            Write(root, "Assets/Other/Alias.cs", """
                using Input = UnityEngine.InputSystem;
                class C { Input.Missing a; Input::Missing b; }
                namespace Shadow {
                    class UnityEngine { public class InputSystem {} }
                    class C { UnityEngine.InputSystem.Missing a; }
                }
                """)
        };
        var actual = PackageNamespaces.Check(root, files, [api]);
        Tests.Check(actual.Count == 13 && actual.Count(d => d.Path == "Assets/Use.cs" && d.Line == 4) == 4 &&
            actual.Count(d => d.Path == "Assets/Editor/Scope.cs" && d.Line == 1) == 2, string.Join("\n", actual));
        Tests.Check(actual.Count(d => d.Path == "Assets/Other/Alias.cs" && d.Line == 2) == 2, "Qualified aliases");
        Tests.Check(actual.SequenceEqual(PackageNamespaces.Check(root, files.Reverse(), [api])), "Binding order");
        Legacy(root + "-legacy", api);
    }

    static void Legacy(string root, Microsoft.CodeAnalysis.SyntaxTree api)
    {
        const string path = "Assets/Editor/ProjectSetup.cs", input = "Assets/Scripts/HeroController.cs";
        string camera = File.ReadAllText(path), hero = File.ReadAllText(input);
        var inputApi = CSharpSyntaxTree.ParseText("""
            namespace UnityEngine.InputSystem { public class Touchscreen { public static Touchscreen current; }
            public enum TouchPhase { Ended } }
            namespace UnityEngine.InputSystem.EnhancedTouch {
            public class Touch { public static Touch[] activeTouches; }
            public class EnhancedTouchSupport { public static void Enable() {} } }
            namespace Unity.Cinemachine { public class CinemachineCamera {} public class CinemachinePositionComposer {}
            public class LensSettings { public static LensSettings Default; public enum OverrideModes { Orthographic } }
            }
            """);
        var files = new[] { Write(root, path, camera), Write(root, input, hero) };
        Tests.Check(PackageNamespaces.Check(root, files, [api, inputApi]).Count == 0, "Legacy sites");
        foreach (var (destination, replacement) in new[] {
            ("Assets/Other/ProjectSetup.cs", camera), (path, camera.Replace("BuildAll()", "BuildXX()")),
            ("Assets/Other/HeroController.cs", hero),
            (path, camera.Replace("<CinemachineBrain>", "<CinemachineCamera>")),
            (path, camera.Replace("camGo.AddComponent<CinemachineBrain>()", "other.AddComponent<CinemachineBrain>()")),
            (path, camera.Replace("using Unity.Cinemachine;", "using static Unity.Cinemachine.CinemachineBrain;")),
            (path, camera.Replace("camGo.AddComponent<CinemachineBrain>();",
                "camGo.AddComponent<CinemachineBrain>(); camGo.AddComponent<CinemachineBrain>();")),
            (input, hero.Replace("void ReadInput()", "void ReadElse()")),
            (input, hero.Replace("var mouse = Mouse.current;", "var mouse = Mouse.current; var copy = Mouse.current;")),
            (input, hero.Replace("ETouch = UnityEngine.InputSystem.EnhancedTouch.Touch",
                "ETouch = UnityEngine.InputSystem.Mouse")) })
            Tests.Check(PackageNamespaces.Check(root, [Write(root, destination, replacement)], [api, inputApi])
                .Count > 0, destination + " legacy mutation");
        Write(root, "Assets/Editor/Owner.asmdef", """{"name":"Different"}""");
        Tests.Check(PackageNamespaces.Check(root, [Write(root, path, camera)], [api, inputApi]).Count > 0, "Owner");
        Directory.Delete(root, true);
    }

    static string Write(string root, string path, string text)
    {
        string file = Path.Combine(root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
        return file;
    }
}
