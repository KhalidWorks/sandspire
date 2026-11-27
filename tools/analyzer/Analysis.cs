using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Sandspire.Analyzer;

public static class Analysis
{
    public static List<Finding> Analyze(string root, string[] files)
    {
        var trees = files.Select(f => CSharpSyntaxTree.ParseText(File.ReadAllText(f), path: f)).ToArray();
        foreach (var tree in trees)
        {
            var errors = tree.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
            if (errors.Length > 0) throw new InvalidDataException(errors[0].ToString());
        }
        var result = new List<Finding>();
        foreach (var tree in trees) AnalyzeFunctions(root, tree, result);
        AnalyzeFields(root, trees, result);
        return result.OrderBy(f => f.Path, StringComparer.Ordinal).ThenBy(f => f.Line)
            .ThenBy(f => f.Declaration, StringComparer.Ordinal).ThenBy(f => f.Metric, StringComparer.Ordinal).ToList();
    }

    static string Relative(string root, SyntaxNode node) => Path.GetRelativePath(root,
        node.SyntaxTree.FilePath).Replace('\\', '/');
    static int Line(SyntaxNode node) => node.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
    static string Name(SyntaxNode node)
    {
        var prefix = node.Ancestors().Where(n => n is BaseNamespaceDeclarationSyntax or BaseTypeDeclarationSyntax or
            MethodDeclarationSyntax or ConstructorDeclarationSyntax or
            LocalFunctionStatementSyntax).Reverse().Select(Part);
        return string.Join(".", prefix.Append(Part(node)));
    }
    static string Part(SyntaxNode node) => node switch
    {
        BaseNamespaceDeclarationSyntax n => n.Name.ToString(),
        TypeDeclarationSyntax t => t.Identifier.Text + (t.TypeParameterList?.ToString() ?? ""),
        BaseTypeDeclarationSyntax t => t.Identifier.Text,
        MethodDeclarationSyntax m => (m.ExplicitInterfaceSpecifier?.ToString() ?? "") + m.Identifier.Text +
            (m.TypeParameterList?.ToString() ?? "") + m.ParameterList,
        ConstructorDeclarationSyntax c => c.Identifier.Text + c.ParameterList,
        LocalFunctionStatementSyntax l => l.Identifier.Text + (l.TypeParameterList?.ToString() ?? "") +
            l.ParameterList + "#" + LocalOrdinal(l),
        _ => ""
    };
    static int LocalOrdinal(LocalFunctionStatementSyntax local)
    {
        var owner = local.Ancestors().First(n => n is MethodDeclarationSyntax or ConstructorDeclarationSyntax or
            LocalFunctionStatementSyntax);
        return owner.DescendantNodes().OfType<LocalFunctionStatementSyntax>().TakeWhile(n => n != local)
            .Count(n => n.Identifier.Text == local.Identifier.Text) + 1;
    }

    static void Add(List<Finding> list, Finding finding)
    {
        if (finding.Actual > finding.Limit) list.Add(finding);
    }

    static void AnalyzeFunctions(string root, SyntaxTree tree, List<Finding> result)
    {
        foreach (var type in tree.GetRoot().DescendantNodes().OfType<TypeDeclarationSyntax>())
            if (type.ParameterList != null)
                Add(result, new Finding((Relative(root, type), Line(type)), Name(type) + ".ctor",
                    "parameters", 5, type.ParameterList.Parameters.Count));
        foreach (var node in tree.GetRoot().DescendantNodes().Where(n => n is MethodDeclarationSyntax or
            ConstructorDeclarationSyntax or LocalFunctionStatementSyntax))
        {
            var (body, parameters, limit) = node switch
            {
                MethodDeclarationSyntax m => ((SyntaxNode)(m.Body ?? (SyntaxNode)m.ExpressionBody?.Expression),
                    m.ParameterList.Parameters.Count, 4),
                ConstructorDeclarationSyntax c => ((SyntaxNode)(c.Body ?? (SyntaxNode)c.ExpressionBody?.Expression),
                    c.ParameterList.Parameters.Count, 5),
                LocalFunctionStatementSyntax l => ((SyntaxNode)(l.Body ?? (SyntaxNode)l.ExpressionBody?.Expression),
                    l.ParameterList.Parameters.Count, 4),
                _ => (null, 0, 4)
            };
            string path = Relative(root, node), name = Name(node);
            int line = Line(node);
            Add(result, new Finding((path, line), name, "parameters", limit, parameters));
            if (body == null) continue;
            var span = body.GetLocation().GetLineSpan();
            int length = span.EndLinePosition.Line - span.StartLinePosition.Line + 1;
            Add(result, new Finding((path, line), name, "length", 40, length));
            var complexity = new Complexity();
            complexity.Visit(body);
            Add(result, new Finding((path, line), name, "cyclomatic", 10, complexity.Cyclomatic));
            Add(result, new Finding((path, line), name, "cognitive", 15, complexity.Cognitive));
        }
    }

    static void AnalyzeFields(string root, SyntaxTree[] trees, List<Finding> result)
    {
        var types = trees.SelectMany(t => t.GetRoot().DescendantNodes().OfType<TypeDeclarationSyntax>())
            .Where(t => t is ClassDeclarationSyntax or RecordDeclarationSyntax)
            .GroupBy(t => Assembly(t.SyntaxTree.FilePath) + "|" + TypeName(t), StringComparer.Ordinal);
        foreach (var group in types)
        {
            var parts = group.ToArray();
            int count = parts.Sum(t => t.Members.OfType<FieldDeclarationSyntax>().Sum(f =>
                f.Declaration.Variables.Count));
            bool data = parts.All(t => t.Members.All(IsDataMember));
            int limit = data && (parts[0] is RecordDeclarationSyntax || parts[0].Identifier.Text.EndsWith("Dto",
                StringComparison.Ordinal) || parts[0].Identifier.Text.EndsWith("DTO", StringComparison.Ordinal)) ?
                20 : 12;
            var first = parts.OrderBy(t => Relative(root, t), StringComparer.Ordinal).ThenBy(Line).First();
            Add(result, new Finding((Relative(root, first), Line(first)), TypeName(first), "fields", limit, count));
        }
    }

    static bool IsDataMember(MemberDeclarationSyntax member) => member switch
    {
        FieldDeclarationSyntax => true,
        PropertyDeclarationSyntax p => p.ExpressionBody == null && p.AccessorList != null &&
            p.AccessorList.Accessors.All(a => a.Body == null && a.ExpressionBody == null),
        BaseTypeDeclarationSyntax => true,
        DelegateDeclarationSyntax => true,
        _ => false
    };

    static string TypeName(TypeDeclarationSyntax t) => string.Join(".",
        t.Ancestors().OfType<BaseNamespaceDeclarationSyntax>().Reverse().Select(n =>
        n.Name.ToString()).Concat(t.AncestorsAndSelf().OfType<TypeDeclarationSyntax>().Reverse().Select(n =>
        n.Identifier.Text + "`" + (n.TypeParameterList?.Parameters.Count ?? 0))));
    static string Assembly(string file)
    {
        var dir = new DirectoryInfo(Path.GetDirectoryName(file));
        bool editor = false;
        while (dir != null && dir.Name != "Assets")
        {
            var definitions = dir.GetFiles("*.asmdef").Concat(dir.GetFiles("*.asmref"))
                .OrderBy(x => x.Name, StringComparer.Ordinal).ToArray();
            if (definitions.Length > 0)
            {
                var definition = definitions[0];
                using var json = JsonDocument.Parse(File.ReadAllText(definition.FullName));
                string property = definition.Extension == ".asmdef" ? "name" : "reference";
                string name = json.RootElement.GetProperty(property).GetString() ?? throw new InvalidDataException(
                    $"Missing {property} in {definition.FullName}");
                if (!name.StartsWith("GUID:", StringComparison.OrdinalIgnoreCase)) return name;
                var assets = dir;
                while (assets != null && assets.Name != "Assets") assets = assets.Parent;
                foreach (string meta in Directory.GetFiles(
                    assets!.FullName, "*.asmdef.meta", SearchOption.AllDirectories))
                    if (File.ReadLines(meta).Any(line => line.Trim() == "guid: " + name.Substring(5)))
                    {
                        using var target = JsonDocument.Parse(File.ReadAllText(meta.Substring(0, meta.Length - 5)));
                        return target.RootElement.GetProperty("name").GetString()!;
                    }
                throw new InvalidDataException($"Unresolved assembly reference {name}");
            }
            if (dir.Name == "Editor") editor = true;
            dir = dir.Parent;
        }
        return editor ? "Editor" : "Assembly-CSharp";
    }
}
