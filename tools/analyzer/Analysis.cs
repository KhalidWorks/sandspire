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
            MemberDeclarationSyntax or AccessorDeclarationSyntax or VariableDeclaratorSyntax or
            LocalFunctionStatementSyntax).Reverse().Select(Part);
        return string.Join(".", prefix.Append(Part(node)));
    }
    static string Part(SyntaxNode node) => node switch
    {
        BaseNamespaceDeclarationSyntax n => n.Name.ToString(),
        TypeDeclarationSyntax t => t.Identifier.Text + (t.TypeParameterList?.ToString() ?? ""),
        BaseTypeDeclarationSyntax t => t.Identifier.Text,
        MethodDeclarationSyntax m => MethodPart(m),
        ConstructorDeclarationSyntax c => c.Identifier.Text + c.ParameterList,
        LocalFunctionStatementSyntax l => LocalPart(l),
        _ => MemberPart(node)
    };
    static string MethodPart(MethodDeclarationSyntax m) => (m.ExplicitInterfaceSpecifier?.ToString() ?? "") +
        m.Identifier.Text + (m.TypeParameterList?.ToString() ?? "") + m.ParameterList;
    static string MemberPart(SyntaxNode node) => node switch
    {
        PropertyDeclarationSyntax p => p.Identifier.Text,
        IndexerDeclarationSyntax i => "this" + i.ParameterList,
        EventDeclarationSyntax e => e.Identifier.Text,
        AccessorDeclarationSyntax a => a.Keyword.Text,
        OperatorDeclarationSyntax o => "operator" + o.OperatorToken.Text + o.ParameterList,
        ConversionOperatorDeclarationSyntax c => c.ImplicitOrExplicitKeyword.Text + c.Type + c.ParameterList,
        DestructorDeclarationSyntax d => "~" + d.Identifier.Text + d.ParameterList,
        VariableDeclaratorSyntax v => v.Identifier.Text,
        _ => ""
    };
    static string LocalPart(LocalFunctionStatementSyntax l) => l.Identifier.Text +
        (l.TypeParameterList?.ToString() ?? "") + l.ParameterList + "#" + LocalOrdinal(l);

    static int LocalOrdinal(LocalFunctionStatementSyntax local)
    {
        var owner = local.Ancestors().FirstOrDefault(n => n is MemberDeclarationSyntax or
            LocalFunctionStatementSyntax or AccessorDeclarationSyntax) ?? local.SyntaxTree.GetRoot();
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
            AnalyzeFunction(root, node, result);
    }

    static void AnalyzeFunction(string root, SyntaxNode node, List<Finding> result)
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
        if (body == null) return;
        var span = body.GetLocation().GetLineSpan();
        int length = span.EndLinePosition.Line - span.StartLinePosition.Line + 1;
        Add(result, new Finding((path, line), name, "length", 40, length));
        var complexity = new Complexity();
        complexity.Visit(body);
        Add(result, new Finding((path, line), name, "cyclomatic", 10, complexity.Cyclomatic));
        Add(result, new Finding((path, line), name, "cognitive", 15, complexity.Cognitive));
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
    public static string Assembly(string file)
    {
        var dir = new DirectoryInfo(Path.GetDirectoryName(file));
        bool editor = false;
        while (dir != null)
        {
            var definitions = dir.GetFiles("*.asmdef").Concat(dir.GetFiles("*.asmref"))
                .OrderBy(x => x.Name, StringComparer.Ordinal).ToArray();
            if (definitions.Length > 1)
                throw new InvalidDataException($"Ambiguous assembly boundary: {dir.FullName}");
            if (definitions.Length > 0)
                return AssemblyName(dir, definitions[0]);
            if (dir.Name is "Assets" or "Packages") break;
            if (dir.Name == "Editor") editor = true;
            dir = dir.Parent;
        }
        return editor ? "Editor" : "Assembly-CSharp";
    }
    static string AssemblyName(DirectoryInfo dir, FileInfo definition)
    {
        using var json = JsonDocument.Parse(File.ReadAllText(definition.FullName));
        string property = definition.Extension == ".asmdef" ? "name" : "reference";
        string name = json.RootElement.GetProperty(property).GetString() ?? throw new InvalidDataException(
            $"Missing {property} in {definition.FullName}");
        if (definition.Extension == ".asmdef") return name;
        while (dir != null && dir.Name is not ("Assets" or "Packages")) dir = dir.Parent;
        string root = dir?.Parent?.FullName ?? throw new InvalidDataException($"No project root for {definition}");
        var roots = new[] { Path.Combine(root, "Assets"), Path.Combine(root, "Packages") }
            .Where(Directory.Exists).ToArray();
        return ResolveAssemblyReference(roots, name);
    }

    static string ResolveAssemblyReference(string[] roots, string name)
    {
        if (!name.StartsWith("GUID:", StringComparison.OrdinalIgnoreCase))
        {
            int count = roots.SelectMany(r => Directory.GetFiles(r, "*.asmdef", SearchOption.AllDirectories))
                .Count(path =>
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(path));
                return doc.RootElement.GetProperty("name").GetString() == name;
            });
            if (count != 1) throw new InvalidDataException($"Unresolved or ambiguous assembly reference {name}");
            return name;
        }
        var matches = roots.SelectMany(r => Directory.GetFiles(r, "*.asmdef.meta", SearchOption.AllDirectories))
            .Where(meta => File.ReadLines(meta).Any(line => line.Trim().Equals("guid: " + name.Substring(5),
                StringComparison.OrdinalIgnoreCase))).ToArray();
        if (matches.Length != 1) throw new InvalidDataException($"Unresolved or ambiguous assembly reference {name}");
        using var target = JsonDocument.Parse(File.ReadAllText(matches[0][..^5]));
        return target.RootElement.GetProperty("name").GetString()!;
    }
}
