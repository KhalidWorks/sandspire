using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace Sandspire.Analyzer;

internal static class Determinism
{
    static readonly Lazy<MetadataReference[]> ReferenceCache = new(() => References().ToArray());

    internal sealed record Diagnostic(string Path, int Line, string Rule, string Message)
    {
        public override string ToString() => $"{Path}:{Line}: {Rule} {Message}";
    }

    internal static IReadOnlyList<Diagnostic> Check(string root, string[] files,
        IEnumerable<MetadataReference> references = null)
    {
        var sources = files.Select(file => (File: file, Owner: Analysis.Assembly(file)))
            .Where(s => Boundaries.Pure.Contains(s.Owner) || s.Owner == "Sandspire.Gameplay.Unity")
            .ToDictionary(s => s.File, s => s.Owner, StringComparer.Ordinal);
        if (sources.Count == 0) return Array.Empty<Diagnostic>();

        var trees = sources.Keys.Select(file => CSharpSyntaxTree.ParseText(File.ReadAllText(file), path: file));
        var compilation = CSharpCompilation.Create("Sandspire.Determinism", trees, references ?? ReferenceCache.Value,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var findings = new HashSet<Diagnostic>();
        var models = compilation.SyntaxTrees.Select(tree => compilation.GetSemanticModel(tree)).ToArray();
        var collections = new UnorderedEnumeration(models);
        foreach (var model in models)
        {
            var tree = model.SyntaxTree;
            string path = Path.GetRelativePath(root, tree.FilePath).Replace('\\', '/');
            foreach (var diagnostic in model.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error))
                Report(findings, path, diagnostic.Location, ("DET901", diagnostic.GetMessage()));
            var inactive = tree.GetRoot().DescendantTrivia().Where(t => t.IsKind(SyntaxKind.DisabledTextTrivia));
            foreach (var trivia in inactive)
                Report(findings, path, trivia.GetLocation(),
                    ("DET900", "inactive source requires manual review"));
            CheckTree(model, (findings, path), sources[tree.FilePath], collections);
        }
        return findings.OrderBy(f => f.Path, StringComparer.Ordinal).ThenBy(f => f.Line)
            .ThenBy(f => f.Rule, StringComparer.Ordinal).ThenBy(f => f.Message, StringComparer.Ordinal).ToArray();
    }

    static IEnumerable<MetadataReference> References()
    {
        const string staged = "/opt/sandspire-libs/unity-builtin/Managed/UnityEngine";
        var configured = Environment.GetEnvironmentVariable("SANDSPIRE_ANALYZER_REFERENCES");
        var unity = configured == null && Directory.Exists(staged)
            ? Directory.GetFiles(staged, "UnityEngine.*Module.dll") : [];
        var extra = configured?.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries) ?? [];
        return RuntimeReferences().Concat(unity.Concat(extra).Distinct(StringComparer.Ordinal)
            .OrderBy(f => f, StringComparer.Ordinal).Select(f => MetadataReference.CreateFromFile(f)));
    }

    internal static IEnumerable<MetadataReference> RuntimeReferences()
    {
        var runtime = Path.GetDirectoryName(typeof(object).Assembly.Location);
        return Directory.GetFiles(runtime!, "*.dll").OrderBy(f => f, StringComparer.Ordinal)
            .Select(f => MetadataReference.CreateFromFile(f));
    }

    static void CheckTree(SemanticModel model, (HashSet<Diagnostic> Findings, string Path) output, string owner,
        UnorderedEnumeration collections)
    {
        foreach (var node in model.SyntaxTree.GetRoot().DescendantNodes())
        {
            if (node is SimpleNameSyntax)
                CheckSymbol(model, node, output);
            if (node is not (CommonForEachStatementSyntax or InvocationExpressionSyntax or QueryExpressionSyntax))
                continue;
            var operation = model.GetOperation(node);
            if (operation is IDynamicInvocationOperation ||
                operation is IForEachLoopOperation { Collection.Type.TypeKind: TypeKind.Dynamic })
                Report(output.Findings, output.Path, node.GetLocation(),
                    ("DET900", "dynamic dispatch requires manual review"));
            if (collections.Enumerates(operation) && !InCopyKeys(model, node, owner))
                Report(output.Findings, output.Path, node.GetLocation(),
                    ("DET003", "enumeration of Dictionary or HashSet"));
        }
    }

    static void CheckSymbol(SemanticModel model, SyntaxNode node, (HashSet<Diagnostic> Findings, string Path) output)
    {
        var symbol = model.GetSymbolInfo(node).Symbol;
        var banned = DeterminismSymbols.Banned(symbol);
        if (banned != null)
            Report(output.Findings, output.Path, node.GetLocation(), ("DET001", $"forbidden API {banned}"));
        if (DeterminismSymbols.HashUse(symbol, node, model) && !InHashOverride(model, node))
            Report(output.Findings, output.Path, node.GetLocation(),
                ("DET002", "hashing outside GetHashCode override"));
    }

    static bool InHashOverride(SemanticModel model, SyntaxNode node)
    {
        var method = BodyOwner(model, node);
        if (method?.Name != "GetHashCode") return false;
        for (var parent = method.OverriddenMethod; parent != null; parent = parent.OverriddenMethod)
            if (parent.ContainingType.SpecialType == SpecialType.System_Object) return true;
        return false;
    }

    static bool InCopyKeys(SemanticModel model, SyntaxNode node, string owner)
    {
        if (owner != "Sandspire.Foundation") return false;
        var method = BodyOwner(model, node);
        if (method is not { Name: "CopyKeys", IsStatic: true, ContainingType.IsStatic: true }) return false;
        var type = method.ContainingType;
        return type.ContainingType == null && type.MetadataName == "Ordered"
            && method.ContainingNamespace.ToDisplayString() == "Sandspire.Foundation"
            && type.GetMembers("CopyKeys").OfType<IMethodSymbol>().Count() == 1;
    }

    static IMethodSymbol BodyOwner(SemanticModel model, SyntaxNode node)
    {
        var scope = node.Ancestors().FirstOrDefault(n => n is BaseMethodDeclarationSyntax
            or LocalFunctionStatementSyntax or AnonymousFunctionExpressionSyntax);
        if (scope is not MethodDeclarationSyntax declaration) return null;
        var body = (SyntaxNode)declaration.Body ?? declaration.ExpressionBody;
        if (body == null || !body.Span.Contains(node.Span)) return null;
        return model.GetDeclaredSymbol(declaration);
    }

    static void Report(HashSet<Diagnostic> findings, string path, Location location, (string Rule, string Text) rule)
        => findings.Add(new Diagnostic(path, location.GetLineSpan().StartLinePosition.Line + 1, rule.Rule, rule.Text));

}
