using System;
using System.IO;
using System.Linq;
using Sandspire.Analyzer;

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
    }

    static string Write(string root, string path, string text)
    {
        string file = Path.Combine(root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
        return file;
    }
}
