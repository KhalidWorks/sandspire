using System;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Sandspire.Analyzer;
static class DeterminismTests
{
    const string Gameplay = "Sandspire.Gameplay.Unity";
    const string Foundation = "Sandspire.Foundation";
    const string Content = "Sandspire.Content";
    const string Collections = """
        using System.Collections.Generic;
        using System.Linq;
        namespace Sandspire.Content;
        """;
    // Exact PR-008B logger bytes, required by the relocation fingerprint.
    const string RelocatedLogger = """
        using System.Collections;
        using UnityEngine;
        using UnityEngine.Networking;

        namespace Sandspire.Infrastructure
        {

        public sealed class BuildShaLogger : MonoBehaviour
        {
        #if UNITY_ANDROID && !UNITY_EDITOR
            [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        #endif
            private static void StartLogging()
            {
                var logger = new GameObject("BuildShaLogger").AddComponent<BuildShaLogger>();
                DontDestroyOnLoad(logger.gameObject);
                logger.StartCoroutine(logger.ReadStamp());
            }

            private IEnumerator ReadStamp()
            {
                using var request = UnityWebRequest.Get(Application.streamingAssetsPath + "/sandspire-sha.txt");
                yield return request.SendWebRequest();
                string sha = request.result == UnityWebRequest.Result.Success
                    ? request.downloadHandler.text.TrimEnd('\r', '\n') : "none";
                Debug.Log("SANDSPIRE BUILD_SHA " + sha);
                Destroy(gameObject);
            }
        }
        }
        """ + "\n";
    static int _checks;
    internal static int Run(string root)
    {
        Forbidden(root);
        MissingUnityReferences(Path.Combine(root, "missing-unity"));
        Hashing(root);
        Enumeration(root);
        EnumerationOrigins(root);
        CopyKeys(root);
        Scope(root);
        StartupReader(Path.Combine(root, "startup-reader"));
        RelocatedSources(Path.Combine(root, "relocated"));
        new EnhancedTouchBindingTests(Check).EnhancedTouchBinding(Path.Combine(root, "enhanced-touch")); return _checks;
    }
    static void Forbidden(string root)
    {
        var cases = new[]
        {
            "new global::System.Random()",
            "global::System.Threading.Thread.CurrentThread",
            "global::System.Threading.Tasks.Task.CompletedTask",
            "global::System.Guid.NewGuid()",
            "global::System.DateTime.Now",
            "global::System.DateTime.UtcNow",
            "global::System.DateTime.Today",
            "global::System.DateTimeOffset.Now",
            "global::System.DateTimeOffset.UtcNow",
            "global::System.Security.Cryptography.RandomNumberGenerator.GetInt32(5)",
            "new[] { 1 }.AsParallel()",
            "global::System.Environment.TickCount",
            "global::System.Environment.TickCount64",
            "global::System.Diagnostics.Stopwatch.StartNew()",
            "Alias.NewGuid()",
            "NewGuid()",
            "global::System.Linq.ParallelEnumerable.AsParallel(new[] { 1 })",
            "ParallelEnumerable.Range(0, 5)",
            "ParallelEnumerable.Repeat(0, 5)",
            "(System.Func<int, int, IEnumerable<int>>)Linq.ParallelEnumerable.Range",
            "(System.Func<int, int, IEnumerable<int>>)Linq.ParallelEnumerable.Repeat<int>",
        };
        foreach (string expression in cases)
            Expect(root, "using System.Collections.Generic; using System.Linq; using Linq = System.Linq; " +
                "using Alias = System.Guid; using static System.Guid; " +
                $"namespace Sandspire.Gameplay.Unity; class C {{ object M() => {expression}; }}", "DET001", Gameplay);
        Expect(root, "namespace Sandspire.Content; class Random { public int Now => 1; } " +
            "class Time { public int NewGuid() => new Random().Now; }");
        Expect(root, "using System.Threading; namespace Sandspire.Content; class C {}", "DET001");
    }
    static void UnitySymbols(string root, string file, MetadataReference[] runtime)
    {
        const string unity = """
            namespace UnityEngine;
            public static class Random { public static int Range(int min, int max) => min; }
            public static class Time { public static int frameCount => 0; }
            """;
        var compilation = CSharpCompilation.Create("UnityEngine.CoreModule",
            new[] { CSharpSyntaxTree.ParseText(unity) }, runtime,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var image = new MemoryStream();
        var emit = compilation.Emit(image);
        Check(emit.Success, string.Join("\n", emit.Diagnostics));
        var references = runtime.Append(MetadataReference.CreateFromImage(image.ToArray())).ToArray();
        File.WriteAllText(file, """
            using Clock = UnityEngine.Time;
            using static UnityEngine.Random;
            namespace Sandspire.Gameplay.Unity;
            class UnitySymbols
            {
                int ClockSample() => Clock.frameCount;
                int RandomSample() => Range(0, 5);
                int QualifiedSample() => global::UnityEngine.Time.frameCount;
            }
            """);
        var findings = Determinism.Check(root, [file], references, allowMissingUnity: true);
        Check(findings.Count != 0 && findings.All(f => f.Rule == "DET001"),
            string.Join("\n", findings));
        Check(new[] { 1, 2, 6, 7, 8 }.SequenceEqual(findings.Select(f => f.Line).Distinct()),
            string.Join("\n", findings));
        File.WriteAllText(file, "class C { object M() => UnityEngine.Time.unavailable; }");
        Check(Determinism.Check(root, [file], references, true) is [{ Rule: "DET001" }, { Rule: "DET901" }], "partial");
    }
    static void MissingUnityReferences(string root)
    {
        string owner = WriteRelocation(root, "Assets/Definition/F.asmdef", $$"""{"name":"{{Gameplay}}"}""");
        File.WriteAllText(owner + ".meta", "guid: 1");
        WriteRelocation(root, "Assets/A/X.asmref", """{"reference":"GUID:1"}""");
        string file = WriteRelocation(root, "Assets/A/F.cs", "using UnityEngine;\nusing UnityEngine.Networking;\n" +
            "using static UnityEngine.Mathf;\nusing Math=UnityEngine.Mathf;\n[CreateAssetMenu]\npartial class D:" +
            "ScriptableObject{Awaitable<int>A;}\npartial class D{string M()=>name;float N()=>Math.Abs(Clamp01(0));\n" +
            "string R()=>UnityWebRequest.Get(Application.streamingAssetsPath).downloadHandler.text;}class Vector3{}");
        var runtime = Determinism.RuntimeReferences().ToArray();
        using var process = System.Diagnostics.Process.Start(startInfo: new("dotnet") { RedirectStandardOutput = true,
            ArgumentList = { "Analyzer.dll", root }, WorkingDirectory = AppContext.BaseDirectory,
            Environment = { ["GITHUB_ACTIONS"] = "true", ["SANDSPIRE_ANALYZER_REFERENCES"] = "" } })!;
        string output = process.StandardOutput.ReadToEnd();
        Check(process.WaitForExit(30000) && process.ExitCode == 0 && output.Split(" DET").Length == 13 &&
            string.Join(" ", output.Split('\n').Where(l => l.Contains(" DET902 ")).Select(l => l[14] + l[26..30])) ==
            "10246 20246 30246 40246 50246 50246 60246 60246 70103 70103 80103 80103", output);
        File.WriteAllText(file, "using UnityEngine.InputSystem.EnhancedTouch;using UnityEngine.Rendering.Universal;" +
            "using UnityEngine.Rendering.RenderGraphModule;using Candidate;" + File.ReadAllText(file) +
            "\nclass Broken{Touch x;Awaitable<int,int> W;InputAction.Misspelled X;UnityEngine.Vectro3 T;" +
            "float M()=>Time.deltaTime+ClampO1(0);object N(Vector3 v)=>v?.GetComponent<D>();" +
            "object Q()=>System.DateTime.UtcNow;int R()=>new Vector3().misspelt;}namespace Candidate{class Touch{}}" +
            "\nclass Pattern{int M(object x)=>x switch{System.IFormattable=>1,UnityEngine.Vector3=>2,_=>0};}");
        var partial = Determinism.Check(root, [file], runtime, true);
        Check(string.Join(" ", partial.Where(d => d.Rule == "DET901").Select(d => d.Line + d.Message[..6])) ==
            "1CS0234 1CS0246 9CS0103 9CS0104 9CS0234 9CS0246 9CS0246 9CS0246 9CS0305 9CS1061 9CS1061 9Unity-" +
            " 10CS0103 10Unity-" && partial.Count(d => d.Rule == "DET001") == 2, string.Join("\n", partial));
        UnitySymbols(root, file, runtime);
        File.WriteAllText(file, "using U = UnityEngine; class C { int M() => U.Random.Range(0, 5); }");
        Check(Determinism.Check(root, [file], runtime, true).Any(d => d.Rule == "DET001") &&
            Determinism.Check(root, [file], runtime).Single().Rule == "DET901", "alias ban and strict standalone");
        File.WriteAllText(owner, "{\"name\":\"" + Content + "\"}");
        Check(Determinism.Check(root, [file], runtime, true).All(d => d.Rule == "DET901"), "pure owner remains strict");
    }
    static void Hashing(string root)
    {
        Expect(root, "namespace Sandspire.Content; class C { int M(object x) => x.GetHashCode(); }", "DET002");
        Expect(root, "namespace Sandspire.Content; class C { int M(object x) { " +
            "System.Func<int> hash = x.GetHashCode; return hash(); } }", "DET002");
        Expect(root, "using H = System.HashCode; namespace Sandspire.Content; class C { H value; }", "DET002");
        Expect(root, "namespace Sandspire.Content; class C { public override int GetHashCode() " +
            "=> System.HashCode.Combine(base.GetHashCode(), 1); }");
        Expect(root, "namespace Sandspire.Content; class C { public new int GetHashCode() " +
            "=> System.HashCode.Combine(0, 1); }", "DET002");
        Expect(root, "namespace Sandspire.Content; class C { public override int GetHashCode() " +
            "=> System.Environment.TickCount; }", "DET001");
        Expect(root, "namespace Sandspire.Content; class C { public override int GetHashCode() { " +
            "int Local() => System.HashCode.Combine(0, 1); return Local(); } }", "DET002");
    }
    static void Enumeration(string root)
    {
        var cases = new[]
        {
            "foreach (var pair in map) { }",
            "_ = map.Count();",
            "_ = Enumerable.ToArray(map);",
            "_ = map.GetEnumerator();",
            "_ = set.GetEnumerator();",
            "_ = map.Values.ToArray();",
            "foreach (var key in map.Keys) { }",
            "IEnumerable<int> a = set; var b = a; _ = b.GetEnumerator();",
            "IDictionary<int,int> a = map; IEnumerable<int> b; b = a.Values; _ = b.Sum();",
            "_ = ((System.Collections.IEnumerable)map).GetEnumerator();",
            "IEnumerable<int> view = set; _ = view?.GetEnumerator();",
            "_ = from key in map.Keys where key > 0 select key;",
            "_ = from key in map.Keys select key;",
            "IEnumerable<int> a = null; a ??= set; foreach (var x in a) { }",
            "IEnumerable<int> a; (a, _) = ((IEnumerable<int>)set, 0); _ = a.GetEnumerator();",
            "var (a, _) = ((IEnumerable<int>)set, 0); _ = a.GetEnumerator();",
            "IEnumerable<int> a = map.Count switch { 0 => set, _ => new int[0] }; _ = a.Sum();",
        };
        foreach (string body in cases) Expect(root, CollectionBody(body), "DET003");
        Expect(root, CollectionBody("_ = map.Count; _ = map.Keys.Contains(1); _ = map[1]; _ = set.Contains(1);"));
        Expect(root, Collections + " class C { IEnumerable<int> field = new HashSet<int>(); " +
            "void M() { foreach (var key in field) { } } }", "DET003");
        Expect(root, CollectionBody("var values = new List<int>(); foreach (int value in values) { }"));
        Expect(root, Collections + " class Dictionary { } class C { object M() => new Dictionary(); }");
    }
    static void EnumerationOrigins(string root)
    {
        var rejected = new[]
        {
            "IDictionary<int,int> view = map; _ = view?.Keys?.GetEnumerator();",
            "IDictionary<int,int> view = map; _ = view?.Values?.ToArray();",
            "_ = new List<int>().SelectMany(x => set);",
            "_ = new List<HashSet<int>>().SelectMany(s => { return s; });",
            "_ = from a in new List<int>() from b in map select b;",
            "_ = new List<int>().AsQueryable().SelectMany(x => set);",
            "if (set is IEnumerable<int> view) foreach (var x in view) { }",
            "switch (set) { case IEnumerable<int> view: _ = view.ToArray(); break; }",
            "_ = new List<int>().Concat(set);",
        };
        foreach (string body in rejected) Expect(root, CollectionBody(body), "DET003");
        Expect(root, CollectionBody("IDictionary<int,int> view = new SortedDictionary<int,int>(); " +
            "_ = view?.Keys?.GetEnumerator();"));
        Expect(root, Collections + " class C { int[] Values => new int[0]; object M(C x) => x?.Values?.ToArray(); }");
        Expect(root, CollectionBody("_ = new List<int[]>().SelectMany(s => s);"));
        Expect(root, CollectionBody("if (new List<int>() is IEnumerable<int> view) _ = view.ToArray();"));
        Expect(root, CollectionBody("_ = new List<int>().Aggregate(set, (acc, x) => acc);"));
    }
    static string CollectionBody(string body) => Collections + " class C { void M(Dictionary<int,int> map, " +
        "HashSet<int> set) { " + body + " } }";
    static void CopyKeys(string root)
    {
        const string start = "using System.Collections.Generic; namespace Sandspire.Foundation; ";
        const string copy = "public static void CopyKeys(HashSet<int> set) { foreach (var key in set) { } }";
        Expect(root, start + "static class Ordered { " + copy + " }", owner: Foundation);
        Expect(root, start + "static class Other { " + copy + " }", "DET003", Foundation);
        Expect(root, start + "static class Ordered { " + copy + " }", "DET003", Content);
        Expect(root, start + "static class Ordered { " + copy +
            " static void Other(HashSet<int> set) { CopyKeys(set); _ = set.GetEnumerator(); } }", "DET003", Foundation);
        Expect(root, start + "static class Ordered { static void CopyKeys(HashSet<int> set) { " +
            "void Local() { foreach (var key in set) { } } Local(); } }", "DET003", Foundation);
    }
    static void Scope(string root)
    {
        string asm = WriteRelocation(root, "Assets/Definition/Scope.asmdef", "{\"name\":\"" + Gameplay + "\"}");
        File.WriteAllText(asm + ".meta", "guid: 123abc");
        string[] sources = { "Input/TouchInputAdapter.cs", "Collision/Candidates.cs", "Spawning/Spawner.cs" };
        foreach (string source in sources) WriteSource(root, source, "GUID:123abc");
        string dll = Path.Combine(AppContext.BaseDirectory, "Analyzer.dll");
        var (exit, output) = Tests.Run("dotnet", $"\"{dll}\" \"{root}\"", Directory.GetCurrentDirectory());
        Check(exit == 1, "analyzer process exit: " + output);
        var diagnostics = sources.OrderBy(s => s, StringComparer.Ordinal)
            .Select(s => $"Assets/{s}:1: DET001 forbidden API System.Random");
        var actual = output.Split('\n').Select(line => line.TrimEnd('\r')).Where(line => line.Contains(" DET001 "));
        Check(diagnostics.SequenceEqual(actual), "sorted diagnostics: " + output);
        Directory.Delete(Path.Combine(root, "Assets"), recursive: true);
        Expect(root, "namespace Sandspire.Presentation; class C { object M() => new System.Random(); }",
            owner: "Sandspire.Presentation");
        Expect(root, "namespace Sandspire.Content; class C { Missing M() => null; }", "DET901");
        Expect(root, "#if UNITY_ANDROID\nclass C {}\n#endif", "DET900");
    }
    static void StartupReader(string root)
    {
        const string folder = "Assets/_Sandspire/Runtime/Gameplay.Unity/";
        const string path = folder + "Build/BuildShaReader.cs";
        const string source = """
            using System.Threading.Tasks;
            namespace Sandspire.Gameplay.Unity.Build;
            public static class BuildShaReader
            {
                public static async Task<string> ReadAsync(
                    System.Func<Task<string>> read) => await read();
            }
            """;
        var references = Determinism.RuntimeReferences().ToArray();
        string owner = WriteRelocation(root, folder + "Owner.asmdef", """{"name":"Sandspire.Gameplay.Unity"}""");
        void AssertRules(string relative, string text, params string[] expected)
        {
            string file = WriteRelocation(root, relative, text);
            var findings = Determinism.Check(root, [file], references);
            Check(findings.Select(f => f.Rule).Order().SequenceEqual(expected),
                relative + ": " + string.Join("\n", findings));
        }
        StartupReaderCases(source, (code, rules) => AssertRules(path, code, rules));
        AssertRules(folder + "Build/Other.cs", source, "DET001", "DET001", "DET001");
        File.WriteAllText(owner, """{"name":"Sandspire.Movement"}""");
        AssertRules(path, source, "DET001", "DET001", "DET001");
    }
    static void StartupReaderCases(string source, Action<string, string[]> check)
    {
        check(source, []);
        check(source.Replace("Task<string>", "global::System.Threading.Tasks.Task<string>"), []);
        check(source.Replace("static class", "class"), ["DET001", "DET001", "DET001"]);
        check(source.Replace("public static class", "class Outer { public static class") + "}",
            ["DET001", "DET001", "DET001"]);
        check(source.Replace(".Build;", ".Build {") + "}\n" +
            "namespace Unrelated { using System.Threading.Tasks; }", ["DET001"]);
        check("global " + source, ["DET001"]);
        check("using Alias = System.Threading.Tasks.Task<string>;\n" + source, ["DET001"]);
        check("using static System.Threading.Tasks.Task<string>;\n" + source, ["DET001"]);
        check(source.Replace("Task<string>", "Task<System.Threading.Thread>"), ["DET001", "DET001"]);
        check(source.Replace("=> await read();", "=> read().GetType().Name;"), ["DET001"]);
        check(source.Replace("=> await read();", "=> nameof(Task<string>.Wait);"), ["DET001"]);
        check(source.Replace("=> await read();", "=> read().Result;"), ["DET001"]);
        foreach (var type in new[] { "", " Task<string>" })
            check(source.Insert(source.LastIndexOf('}'), $"static Task<string> Create() => new{type}(() => \"x\");\n"),
                ["DET001"]);
        check(source.Replace("=> await read();", "=> ((dynamic)read()).Unknown();"), ["DET900"]);
        check(source.Replace("class BuildShaReader", "class Other"), ["DET001", "DET001", "DET001"]);
        check(source.Replace("class BuildShaReader", "class BuildShaReader<T>"), ["DET001", "DET001", "DET001"]);
        check(source.Replace("=> await read();", "=> await Task.FromResult(\"x\");"), ["DET001"]);
        check(source + "\npublic class Other { Task<string> field; }", ["DET001"]);
        check(source.Insert(source.LastIndexOf('}'), "static Task Field;\n"), ["DET001"]);
        check(source + "\n#if NEVER\nclass Hidden {}\n#endif", ["DET900"]);
        check(source.Insert(source.LastIndexOf('}'), "static Missing Field;\n"), ["DET901"]);
        check(source.Replace("=> await read();", "=> System.DateTime.Now.ToString();"), ["DET001"]);
        check(source.Replace("=> await read();", "=> (await read()).GetHashCode().ToString();"), ["DET002"]);
        check(source.Insert(source.LastIndexOf('}'),
            "static void Read(System.Collections.Generic.HashSet<int> s) { foreach (int i in s) {} }\n"), ["DET003"]);
    }
    static void RelocatedSources(string root)
    {
        const string prefix = "Assets/_Sandspire/Runtime/Gameplay.Unity/";
        string[] paths = { "Legacy/Metrics.cs", "Build/BuildShaLogger.cs" };
        string[] sources = paths.Select(path => WriteRelocation(root, prefix + path,
            path == "Build/BuildShaLogger.cs" ? RelocatedLogger :
                File.ReadAllText(File.Exists(prefix + path) ? prefix + path :
                    "Assets/Scripts/" + Path.GetFileName(path)))).ToArray();
        string owner = WriteRelocation(root, prefix + "Owner.asmdef", """{"name":"Sandspire.Gameplay.Unity"}""");
        var references = Determinism.RuntimeReferences().ToArray();
        var unchanged = Determinism.Check(root, sources, references);
        Check(unchanged.Count == 0, "pinned sources with no Unity references");
        const string forbidden = "class NewSource { object Read() => System.DateTime.Now; Missing field; }";
        string added = WriteRelocation(root, prefix + "Legacy/NewSource.cs", forbidden);
        var newFindings = Determinism.Check(root, sources.Append(added).ToArray(), references);
        Check(newFindings.Select(f => f.Rule).Order().SequenceEqual(new[] { "DET001", "DET901" }) &&
            newFindings.All(f => f.Path == prefix + "Legacy/NewSource.cs"), "new source remains checked");
        string original = File.ReadAllText(sources[0]);
        string copied = WriteRelocation(root, prefix + "Legacy/Copy.cs", original);
        Check(HasClockFinding(root, copied, references), "copy remains checked");
        File.AppendAllText(sources[0], "// changed");
        Check(HasClockFinding(root, sources[0], references), "edited relocation remains checked");
        File.WriteAllText(sources[0], original);
        File.WriteAllText(owner, """{"name":"Sandspire.Foundation"}""");
        Check(HasClockFinding(root, sources[0], references), "pure assembly remains checked at exact path");
    }
    static bool HasClockFinding(string root, string file, MetadataReference[] references) =>
        Determinism.Check(root, [file], references).Any(f => f.Rule == "DET001" && f.Message.Contains("DateTime.Now"));
    static string WriteRelocation(string root, string path, string source)
    {
        string file = Path.Combine(root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, source);
        return file;
    }
    static void WriteSource(string root, string source, string reference)
    {
        string path = Path.Combine(root, "Assets", source);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(Path.ChangeExtension(path, ".asmref"), "{\"reference\":\"" + reference + "\"}");
        File.WriteAllText(path, "namespace Sandspire.Gameplay.Unity; class " + Path.GetFileNameWithoutExtension(path)
            + " { object M() => new System.Random(); }");
    }
    static int AnalyzerExit(string root, out string output)
    {
        var original = Console.Out;
        using var capture = new StringWriter();
        try
        {
            Console.SetOut(capture);
            return Program.Main(new[] { root });
        }
        finally
        {
            Console.SetOut(original);
            output = capture.ToString();
        }
    }
    static void Expect(string root, string code, string rule = null, string owner = Content)
    {
        WriteRelocation(root, "Assets/Fixture/Fixture.asmdef", "{\"name\":\"" + owner + "\"}");
        WriteRelocation(root, "Assets/Fixture/Fixture.cs", code);
        try
        {
            int exit = AnalyzerExit(root, out string output);
            bool expected = rule == null ? !output.Contains(" DET") : output.Contains($" {rule} ");
            bool clean = rule == "DET901" || !output.Contains(" DET901 ");
            int expectedExit = rule is null or "DET900" ? 0 : 1;
            Check(expected && clean && exit == expectedExit, code + "\n" + output);
        }
        finally { Directory.Delete(Path.Combine(root, "Assets"), recursive: true); }
    }
    static void Check(bool condition, string detail)
    {
        _checks++;
        if (!condition) throw new Exception(detail);
    }
}
