using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Sandspire.Analyzer;

public static class PackageNamespaces
{
    const string Editor = "Sandspire.Editor";
    const string Infrastructure = "Sandspire.Infrastructure";
    static readonly (string Name, string[] Owners, string Phase)[] Restrictions =
    [
        ("UnityEngine.InputSystem", ["Sandspire.Gameplay.Unity"], null),
        ("Unity.Cinemachine", ["Sandspire.Presentation"], null),
        ("UnityEngine.UIElements", ["Sandspire.UI", Editor], null),
        ("Newtonsoft.Json", ["Sandspire.Content", Infrastructure, Editor], null),
        ("UnityEngine.AddressableAssets", [Infrastructure, Editor], "P3"),
        ("DG.Tweening", [], null),
        ("Cysharp.Threading.Tasks", [], null),
        ("UnityEngine.Purchasing", [], "P7"),
        ("Firebase", [], "P7"),
        ("Unity.Services.LevelPlay", [], "P7")
    ];

    public sealed record Diagnostic(string Path, int Line, string Owner, string Namespace, string Reason)
    {
        public override string ToString() => $"{Path}:{Line}: {Owner}: {Namespace}: {Reason}";
    }

    public static IReadOnlyList<Diagnostic> Check(string root, IEnumerable<string> files)
    {
        root = Path.GetFullPath(root);
        var embedded = EmbeddedFolders(root);
        return files.Select(file => Path.GetFullPath(file, root)).Distinct(StringComparer.Ordinal)
            .Select(file => (File: file, Path: Path.GetRelativePath(root, file).Replace('\\', '/')))
            .Where(source => IsProjectSource(source.Path, embedded))
            .SelectMany(source => CheckFile(root, source.File, source.Path))
            .OrderBy(d => d.Path, StringComparer.Ordinal).ThenBy(d => d.Line)
            .ThenBy(d => d.Namespace, StringComparer.Ordinal).ToArray();
    }

    static HashSet<string> EmbeddedFolders(string root)
    {
        var folders = new HashSet<string>(StringComparer.Ordinal);
        string policyPath = Path.Combine(root, "dependency-allowlist.json");
        if (!File.Exists(policyPath)) return folders;
        using var policy = JsonDocument.Parse(File.ReadAllText(policyPath));
        foreach (var package in policy.RootElement.GetProperty("packages").EnumerateObject())
        {
            if (package.Value.GetProperty("source").GetString() != "embedded") continue;
            string folder = package.Value.GetProperty("folder").GetString();
            if (File.Exists(Path.Combine(root, "Packages", folder, "package.json"))) folders.Add(folder);
        }
        return folders;
    }

    static bool IsProjectSource(string path, HashSet<string> embedded)
    {
        if (!path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)) return false;
        string[] parts = path.Split('/');
        return parts[0] == "Assets" || (parts.Length >= 3 && parts[0] == "Packages" && embedded.Contains(parts[1]));
    }

    static IEnumerable<Diagnostic> CheckFile(string root, string file, string path)
    {
        string owner = Analysis.Assembly(root, file);
        var syntax = CSharpSyntaxTree.ParseText(File.ReadAllText(file), path: file).GetRoot();
        foreach (var node in syntax.DescendantNodes())
        {
            if (!IsChainRoot(node)) continue;
            string name = DottedName(node);
            if (name == null) continue;
            var restriction = Restrictions.FirstOrDefault(r => name == r.Name ||
                name.StartsWith(r.Name + ".", StringComparison.Ordinal));
            if (restriction.Name == null) continue;
            string reason = Rejection(owner, restriction.Owners, restriction.Phase);
            if (reason == null) continue;
            int line = node.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
            yield return new Diagnostic(path, line, owner, restriction.Name, reason);
        }
    }

    static string Rejection(string owner, string[] owners, string phase)
    {
        if (owners.Length != 0 && !owners.Contains(owner, StringComparer.Ordinal))
            return "API forbidden for this assembly";
        if (phase != null) return $"direct API deferred until {phase}";
        return owners.Length == 0 ? "API forbidden" : null;
    }

    static bool IsChainRoot(SyntaxNode node) => node switch
    {
        SimpleNameSyntax => node.Parent is UsingDirectiveSyntax,
        NameSyntax or MemberAccessExpressionSyntax =>
            node.Parent is not (NameSyntax or BaseNamespaceDeclarationSyntax) &&
            node.Parent?.IsKind(SyntaxKind.SimpleMemberAccessExpression) != true,
        _ => false
    };

    static string DottedName(SyntaxNode node) => node switch
    {
        SimpleNameSyntax name => name.Identifier.ValueText,
        QualifiedNameSyntax name => Append(DottedName(name.Left), name.Right),
        AliasQualifiedNameSyntax name when name.Alias.Identifier.Text == "global" => name.Name.Identifier.ValueText,
        MemberAccessExpressionSyntax access when access.IsKind(SyntaxKind.SimpleMemberAccessExpression) =>
            Append(DottedName(access.Expression), access.Name),
        _ => null
    };

    static string Append(string prefix, SimpleNameSyntax name) =>
        prefix == null ? null : prefix + "." + name.Identifier.ValueText;
}
