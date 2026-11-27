using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Sandspire.Analyzer;

public record Finding(string Path, int Line, string Declaration, string Metric, int Limit, int Actual)
{
    public string Key => $"{Path}|{Declaration}|{Metric}";
    public override string ToString() => $"{Path}:{Line}: {Declaration}: {Metric} limit {Limit}, actual {Actual}";
}

public static class Program
{
    public static int Main(string[] args)
    {
        try { return Run(args); }
        catch (Exception e) { Console.Error.WriteLine($"Analyzer error: {e.Message}"); return 2; }
    }

    static int Run(string[] args)
    {
        string root = Path.GetFullPath(args.Length > 0 ? args[0] : ".");
        string assets = Path.Combine(root, "Assets");
        if (!Directory.Exists(assets)) throw new DirectoryNotFoundException(assets);
        var files = Directory.GetFiles(assets, "*.cs", SearchOption.AllDirectories).OrderBy(x => x,
            StringComparer.Ordinal).ToArray();
        var findings = Analysis.Analyze(root, files);
        string baselinePath = Path.Combine(root, "tools/analyzer/baseline.txt");
        var baseline = File.Exists(baselinePath) ? File.ReadAllLines(baselinePath).Where(x => x.Length > 0)
            .Select(x => x.Split('|')).ToDictionary(x => string.Join('|', x.Take(3)), x => int.Parse(x[3]),
                StringComparer.Ordinal) : new();
        var violations = findings.Where(f => !baseline.TryGetValue(f.Key, out int value) || f.Actual > value).ToArray();
        foreach (var finding in violations) Console.WriteLine(finding);
        Console.WriteLine($"Analyzer: {(violations.Length == 0 ? "PASS" : "FAIL")} ({violations.Length} violations)");
        return violations.Length == 0 ? 0 : 1;
    }
}
