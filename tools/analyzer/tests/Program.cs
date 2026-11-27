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
    static void Check(bool condition, string message) { count++; if (!condition) throw new Exception(message); }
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
        var nested = Analyze("class C { void M(){ if(true){if(true){" + Ifs(5) + "}} } }");
        Check(Has(nested, "cognitive", 18), "nesting");
        Check(!Analyze("class C { void M(){ System.Action a = () => {" + Ifs(20) + "}; } }").Any(), "lambda excluded");
        var complexity = new Complexity();
        complexity.Visit(CSharpSyntaxTree.ParseText("class C { void M(){ if (a && b) {} " +
            "switch(x) { case 1: break; default: break; } } }").GetRoot());
        Check(complexity.Cyclomatic == 5 && complexity.Cognitive == 3, "compound and switch");
        Check(Has(Analyze("class C { static " + Fields(13) + " }"), "fields", 13), "static fields");
        Check(!Analyze("class C { " + Fields(12) + " class N { " + Fields(12) + " } }").Any(),
            "nested fields separate");
        bool failed = false;
        try { Analyze("class {"); } catch (InvalidDataException) { failed = true; }
        Check(failed, "parse failure");
    }
    static (int, string) Run(string exe, string args, string cwd)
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
        RunnerFailure(repo);
    }
    static void RunnerFailure(string repo)
    {
        string bin = Path.Combine(root, "bin");
        Directory.CreateDirectory(bin);
        string fake = Path.Combine(bin, "dotnet");
        File.WriteAllText(fake, "#!/bin/sh\nexit 7\n");
        File.SetUnixFileMode(fake, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        var start = new ProcessStartInfo("python3", "tools/ci/run_all.py") { WorkingDirectory = repo,
            RedirectStandardOutput = true, RedirectStandardError = true };
        start.Environment["PATH"] = bin + Path.PathSeparator + Environment.GetEnvironmentVariable("PATH");
        using var process = Process.Start(start);
        string output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
        process.WaitForExit();
        Check(process.ExitCode != 0 && output.Contains("ALL: FAIL"), "runner propagates failure");
    }
    static int Main()
    {
        try { Metrics(); Coverage(); Integration(); Console.WriteLine($"PASS: {count} checks"); return 0; }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }
}
