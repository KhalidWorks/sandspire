using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Sandspire.Analyzer;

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
        var boundaries = Boundaries.Check(root, files);
        string packages = Path.Combine(root, "Packages");
        var embedded = Directory.Exists(packages) ? Directory.GetFiles(packages, "*.cs", SearchOption.AllDirectories)
            : Array.Empty<string>();
        bool hostedWithoutReferences = Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true"
            && Environment.GetEnvironmentVariable("SANDSPIRE_ANALYZER_REFERENCES") == null;
        var determinism = Determinism.Check(root, files.Concat(embedded).ToArray(),
            allowMissingUnity: hostedWithoutReferences);
        var packageViolations = PackageNamespaces.Check(root, files.Concat(embedded));
        foreach (var error in boundaries) Console.WriteLine(error);
        foreach (var finding in violations) Console.WriteLine(finding);
        foreach (var diagnostic in determinism) Console.WriteLine(diagnostic);
        foreach (var diagnostic in packageViolations) Console.WriteLine(diagnostic);
        int count = violations.Length + boundaries.Count + packageViolations.Count
            + determinism.Count(d => d.Rule is not ("DET900" or "DET902"));
        int deferred = determinism.Count(d => d.Rule == "DET902");
        if (deferred != 0)
            Console.WriteLine($"Analyzer: {deferred} diagnostics require Unity metadata, full binding pending");
        Console.WriteLine($"Analyzer: {(count == 0 ? "PASS" : "FAIL")} ({count} violations)");
        return count == 0 ? 0 : 1;
    }
}
