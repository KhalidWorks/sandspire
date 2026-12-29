using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using Sandspire.Analyzer;
using Microsoft.CodeAnalysis.CSharp;

static class Tests
{
    static int count;
    static string root = Path.Combine(Path.GetTempPath(), "sandspire-analyzer-" + Guid.NewGuid());
    internal static void Check(bool condition, string message)
    { count++; if (!condition) throw new Exception(message); }
    static Finding[] Analyze(string source, string extra = "")
    {
        string assets = Path.Combine(root, "Assets");
        Directory.CreateDirectory(assets);
        File.WriteAllText(Path.Combine(assets, "A.cs"), source);
        File.WriteAllText(Path.Combine(assets, "B.cs"), extra);
        return Analysis.Analyze(root, Directory.GetFiles(assets, "*.cs")).ToArray();
    }
    static bool Has(Finding[] f, string metric, int value) => f.Any(x => x.Metric == metric && x.Actual == value);
    static string Fields(int n) => "int " + string.Join(",", Enumerable.Range(0, n).Select(i => "f" + i)) + ";";
    static string Ifs(int n) => string.Concat(Enumerable.Repeat("if(true){}", n));
    static string Body(int n) => "{\n" + string.Concat(Enumerable.Repeat(";\n", n - 2)) + "}";
    static string Args(int n) => string.Join(",", Enumerable.Range(0, n).Select(i => "int p" + i));
    static void Metrics()
    {
        Check(!Has(Analyze("class C { void M() " + Body(40) + "}"), "length", 40), "length limit");
        Check(Has(Analyze("class C { void M() " + Body(41) + "}"), "length", 41), "length above");
        Check(!Has(Analyze("class C { void M(" + Args(4) + "){} }"), "parameters", 4), "parameters limit");
        Check(Has(Analyze("class C { void M(" + Args(5) + "){} }"), "parameters", 5), "parameters above");
        Check(!Has(Analyze("class C { C(" + Args(5) + "){} }"), "parameters", 5), "constructor limit");
        Check(Has(Analyze("class C { C(" + Args(6) + "){} }"), "parameters", 6), "constructor above");
        Check(!Has(Analyze("record C(" + Args(5) + ");"), "parameters", 5), "primary constructor limit");
        Check(Has(Analyze("record C(" + Args(6) + ");"), "parameters", 6), "primary constructor above");
        Check(!Has(Analyze("class C { void M(){" + Ifs(9) + "} }"), "cyclomatic", 10), "cyclomatic limit");
        Check(Has(Analyze("class C { void M(){" + Ifs(10) + "} }"), "cyclomatic", 11), "cyclomatic above");
        Check(!Has(Analyze("class C { void M(){" + Ifs(15) + "} }"), "cognitive", 15), "cognitive limit");
        Check(Has(Analyze("class C { void M(){" + Ifs(16) + "} }"), "cognitive", 16), "cognitive above");
        Check(!Has(Analyze("class C {" + Fields(12) + "}"), "fields", 12), "fields limit");
        Check(Has(Analyze("partial class C {" + Fields(7) + "}", "partial class C {" + Fields(6) + "}"), "fields",
            13), "partial fields");
        Check(!Has(Analyze("record Data {" + Fields(20) + "}"), "fields", 20), "record limit");
        Check(Has(Analyze("record Data {" + Fields(21) + "}"), "fields", 21), "record above");
        Check(Has(Analyze("class DataDto {" + Fields(13) + " void M(){} }"), "fields", 13), "logic excludes dto");
        Check(Has(Analyze("class DataDto {" + Fields(13) + " int P => 1; }"), "fields", 13),
            "computed property excludes dto");
    }
    static void Coverage()
    {
        Check(Has(Analyze("class C { int M()=>" + string.Join("+", Enumerable.Repeat("\n1", 41)) + "; }"), "length",
            41), "expression body");
        var local = Analyze("class C { void M(){ void L(){" + Ifs(10) + "} } }");
        Check(local.Count(x => x.Metric == "cyclomatic") == 1 && local[0].Declaration.Contains("L("),
            "local function isolation");
        var getter = Analyze("class C { int P { get { int L(){" + Ifs(10) + " return 1; } return L(); } } }");
        Check(getter.Any(x => x.Declaration.Contains("P.get.L(") && x.Metric == "cyclomatic"), "getter local");
        var nested = Analyze("class C { void M(){ if(true){if(true){" + Ifs(5) + "}} } }");
        Check(Has(nested, "cognitive", 18), "nesting");
        var nestedElse = Analyze("class C { void M(){ if(true){} else {" + Ifs(8) + "} } }");
        Check(Has(nestedElse, "cognitive", 17), "nesting inside else");
        var chain = Analyze("class C { void M(){ if(true){}" +
            string.Concat(Enumerable.Repeat("else if(true){}", 5)) + "} }");
        Check(!chain.Any(x => x.Metric == "cognitive"), "flat else-if chain");
        Check(!Analyze("class C { void M(){ System.Action a = () => {" + Ifs(20) + "}; } }").Any(), "lambda excluded");
        var complexity = new Complexity();
        complexity.Visit(CSharpSyntaxTree.ParseText("class C { void M(){ if (a && b) {} " +
            "switch(x) { case 1: break; default: break; } } }").GetRoot());
        Check(complexity.Cyclomatic == 5 && complexity.Cognitive == 3, "compound and switch");
        var patterns = new Complexity();
        patterns.Visit(CSharpSyntaxTree.ParseText(
            "class C { void M(){ if (x is > 1 and < 3 or 5) {} x ??= y; } }").GetRoot());
        Check(patterns.Cyclomatic == 5 && patterns.Cognitive == 4, "pattern and coalesce assignment");
        var constructs = new Complexity();
        constructs.Visit(CSharpSyntaxTree.ParseText("class C { void M(){ for(;;){} foreach(var x in xs){} " +
            "while(a){} do{}while(a); try{}catch{} var y = a ? 1 : 2; " +
            "var z = x switch { 1 => 2, _ => 3 }; } }").GetRoot());
        Check(constructs.Cyclomatic == 9 && constructs.Cognitive == 7, "loops, catch, ternary, switch expression");
        var identities = Analyze("class C<T> { void M<U>(){" + Ifs(10) + "} void M<V>(){" + Ifs(10) + "} " +
            "void X(){ { void L(){" + Ifs(10) + "} } { void L(){" + Ifs(10) + "} } } }");
        Check(identities.Where(x => x.Metric == "cyclomatic").Select(x => x.Declaration).Distinct().Count() == 4,
            "distinct declaration identities");
        Check(Has(Analyze("class C { static " + Fields(13) + " }"), "fields", 13), "static fields");
        Check(!Analyze("class C { " + Fields(12) + " class N { " + Fields(12) + " } }").Any(),
            "nested fields separate");
        bool failed = false;
        try { Analyze("class {"); } catch (InvalidDataException) { failed = true; }
        Check(failed, "parse failure");
    }
    static void AssemblyReferences()
    {
        string assets = Path.Combine(root, "Assets");
        string a = Path.Combine(assets, "Definition"), b = Path.Combine(assets, "Reference");
        string c = Path.Combine(assets, "Other");
        Directory.CreateDirectory(a); Directory.CreateDirectory(b); Directory.CreateDirectory(c);
        File.WriteAllText(Path.Combine(a, "A.asmdef"), "{\"name\":\"Game\"}");
        File.WriteAllText(Path.Combine(b, "A.asmref"), "{\"reference\":\"Game\"}");
        File.WriteAllText(Path.Combine(c, "B.asmdef"), "{\"name\":\"Other\"}");
        string first = Path.Combine(a, "A.cs"), second = Path.Combine(b, "B.cs"), third = Path.Combine(c, "C.cs");
        File.WriteAllText(first, "partial class Shared {" + Fields(10) + "}");
        File.WriteAllText(second, "partial class Shared {" + Fields(10) + "}");
        File.WriteAllText(third, "partial class Shared {" + Fields(10) + "}");
        var findings = Analysis.Analyze(root, new[] { first, second, third });
        Check(findings.Count == 1 && Has(findings.ToArray(), "fields", 20), "asmref partial assembly grouping");
        File.WriteAllText(Path.Combine(a, "A.asmdef.meta"), "guid: abc123\n");
        File.WriteAllText(Path.Combine(b, "A.asmref"), "{\"reference\":\"GUID:abc123\"}");
        findings = Analysis.Analyze(root, new[] { first, second, third });
        Check(findings.Count == 1 && Has(findings.ToArray(), "fields", 20), "GUID asmref grouping");
        string package = Path.Combine(root, "Packages", "Sample");
        Directory.CreateDirectory(package);
        File.Move(Path.Combine(a, "A.asmdef"), Path.Combine(package, "A.asmdef"));
        File.Move(Path.Combine(a, "A.asmdef.meta"), Path.Combine(package, "A.asmdef.meta"));
        Check(Analysis.Assembly(root, second) == "Game", "package GUID asmref");
        File.WriteAllText(Path.Combine(b, "A.asmref"), "{\"reference\":\"Game\"}");
        Check(Analysis.Assembly(root, second) == "Game", "package name asmref");
        string nested = Path.Combine(b, "Packages");
        Directory.CreateDirectory(nested);
        Check(Analysis.Assembly(root, Path.Combine(nested, "Nested.cs")) == "Game", "nested Packages inherits owner");
        File.Move(Path.Combine(b, "A.asmref"), Path.Combine(nested, "A.asmref"));
        Check(Analysis.Assembly(root, Path.Combine(nested, "Nested.cs")) == "Game", "nested Packages asmref resolves");
        Directory.Delete(Path.Combine(root, "Packages"), true);
        Directory.Delete(a, true); Directory.Delete(b, true); Directory.Delete(c, true);
    }
    static void BoundaryChecks()
    {
        string dir = Path.Combine(root, "Assets/_Sandspire/Runtime/Features/Movement/Core");
        Directory.CreateDirectory(dir);
        string asm = Path.Combine(dir, "Movement.asmdef"), file = Path.Combine(dir, "Move.cs");
        File.WriteAllText(asm, "{\"name\":\"Sandspire.Movement\"}");
        File.WriteAllText(file, "namespace Sandspire.Movement.Core; class Move {} ");
        Check(!Boundaries.Check(root, new[] { file }).Any(), "valid namespace");
        File.WriteAllText(file, "namespace Sandspire.Combat; class Move {} ");
        Check(Boundaries.Check(root, new[] { file }).Any(), "wrong namespace");
        File.WriteAllText(file, "using U = UnityEngine.Vector3; namespace Sandspire.Movement; class Move {} ");
        Check(Boundaries.Check(root, new[] { file }).Any(x => x.Contains("UnityEngine")), "engine alias");
        File.WriteAllText(asm, "{\"name\":\"Sandspire.Combat\"}");
        Check(Boundaries.Check(root, new[] { file }).Any(x => x.Contains("conflicts")), "feature owner");
        File.WriteAllText(asm, "{\"name\":\"Sandspire.Movement\"}");
        File.WriteAllText(file, "using UnityEditor; namespace Sandspire.Movement; class Move {} ");
        Check(Boundaries.Check(root, new[] { file }).Any(x => x.Contains("UnityEditor")), "editor API");
        foreach (var (area, owner) in new[] { ("Unity", "Sandspire.Gameplay.Unity"),
            ("Tests", "Sandspire.Tests.Core") })
        {
            string target = Path.Combine(root, "Assets", owner);
            string featureDir = Path.Combine(Directory.GetParent(dir)!.FullName, area);
            Directory.CreateDirectory(target); Directory.CreateDirectory(featureDir);
            File.WriteAllText(Path.Combine(target, "Target.asmdef"), "{\"name\":\"" + owner + "\"}");
            File.WriteAllText(Path.Combine(featureDir, "Target.asmref"), "{\"reference\":\"" + owner + "\"}");
            string source = Path.Combine(featureDir, "Move.cs");
            File.WriteAllText(source, "namespace Sandspire.Movement." + area + "; class Move {} ");
            Check(!Boundaries.Check(root, new[] { source }).Any(), "feature " + area + " owner");
            File.WriteAllText(Path.Combine(featureDir, "Target.asmref"),
                "{\"reference\":\"Sandspire.Movement\"}");
            Check(Boundaries.Check(root, new[] { source }).Any(x => x.Contains("conflicts")),
                "feature " + area + " rejects feature assembly");
        }
        Directory.Delete(Path.Combine(root, "Assets/_Sandspire"), true);
    }
    internal static (int, string) Run(string exe, string args, string cwd)
    {
        using var p = Process.Start(new ProcessStartInfo(exe, args) { WorkingDirectory = cwd, RedirectStandardOutput
            = true, RedirectStandardError = true });
        string output = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
        p.WaitForExit();
        return (p.ExitCode, output);
    }
    static void Integration()
    {
        string repo = Directory.GetCurrentDirectory();
        string dll = Path.Combine(AppContext.BaseDirectory, "Analyzer.dll");
        Analyze("class C { void M(" + Args(5) + "){} }");
        var violation = Run("dotnet", $"\"{dll}\" \"{root}\"", repo);
        Check(violation.Item1 != 0 && violation.Item2.Contains("parameters limit 4, actual 5"),
            "exit and diagnostic: " + violation.Item2);
        Directory.CreateDirectory(Path.Combine(root, "tools/analyzer"));
        File.WriteAllText(Path.Combine(root, "tools/analyzer/baseline.txt"), "Assets/A.cs|C.M(" + Args(5) +
            ")|parameters|5\n");
        Check(Run("dotnet", $"\"{dll}\" \"{root}\"", repo).Item1 == 0, "baseline accepted");
        File.WriteAllText(Path.Combine(root, "tools/analyzer/baseline.txt"), "Assets/A.cs|C.M(" + Args(5) +
            ")|parameters|4\n");
        Check(Run("dotnet", $"\"{dll}\" \"{root}\"", repo).Item1 != 0, "baseline increase");
        File.WriteAllText(Path.Combine(root, "tools/analyzer/baseline.txt"), "");
        Check(Run("dotnet", $"\"{dll}\" \"{root}\"", repo).Item1 != 0, "baseline new violation");
        Analyze("class C {}");
        File.WriteAllText(Path.Combine(root, "Assets/A.cs"), "class {");
        var invalid = Run("dotnet", $"\"{dll}\" \"{root}\"", repo);
        Check(invalid.Item1 != 0 && invalid.Item2.Contains("error"), "invalid input exit");
    }
    static void PackageViolationsFailAnalyzer()
    {
        const string metric = "Assets/A.cs|C.M(int p0,int p1,int p2,int p3,int p4)|parameters|5\n";
        string args = $"\"{Path.Combine(AppContext.BaseDirectory, "Analyzer.dll")}\" \"{root}\"";
        string repo = Directory.GetCurrentDirectory();
        File.WriteAllText(Path.Combine(root, "tools/analyzer/baseline.txt"), metric);
        string source = "class C { void M(" + Args(5) + "){} }";
        Analyze(source);
        Check(Run("dotnet", args, repo).Item1 == 0, "clean package gate with baseline");
        Analyze("using Firebase.Analytics; using DG.Tweening;\n#line 220\n" + source,
            "\nusing Newtonsoft.Json;");
        var (exit, output) = Run("dotnet", args, repo);
        var diagnostics = output.Split('\n').Select(line => line.TrimEnd('\r'))
            .Where(line => line.StartsWith("Assets/", StringComparison.Ordinal));
        Check(exit == 1 && diagnostics.SequenceEqual(new[] {
            "Assets/A.cs:1: Assembly-CSharp: DG.Tweening: API forbidden",
            "Assets/A.cs:1: Assembly-CSharp: Firebase: direct API deferred until P7",
            "Assets/B.cs:2: Assembly-CSharp: Newtonsoft.Json: API forbidden for this assembly"
        }), output);
    }

    static int Main()
    {
        try
        {
            Metrics(); Coverage(); AssemblyReferences(); BoundaryChecks(); Integration();
            PackageViolationsFailAnalyzer();
            count += DeterminismTests.Run(Path.Combine(root, "determinism"));
            GameplayBindingTests.Run(Path.Combine(root, "gameplay-binding"));
            PackageNamespaceTests.Run(Path.Combine(root, "packages"));
            Console.WriteLine($"PASS: {count} checks"); return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }
}
