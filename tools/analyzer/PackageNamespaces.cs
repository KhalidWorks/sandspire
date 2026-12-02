using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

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

    public static IReadOnlyList<Diagnostic> Check(string root, IEnumerable<string> files,
        IEnumerable<SyntaxTree> definitions = null)
    {
        root = Path.GetFullPath(root);
        var embedded = EmbeddedFolders(root);
        var sources = files.Select(file => Path.GetFullPath(file, root)).Distinct(StringComparer.Ordinal)
            .Select(file => (File: file, Path: Path.GetRelativePath(root, file).Replace('\\', '/')))
            .Where(source => IsProjectSource(source.Path, embedded))
            .ToLookup(s => Analysis.Assembly(root, s.File), s => (Tree: Parse(s.File), s.Path), StringComparer.Ordinal);
        var api = (definitions == null ? PackageApi.Value : Compile("PackageApi", definitions)).ToMetadataReference();
        var runtime = Compile("Assembly-CSharp", sources["Assembly-CSharp"].Select(s => s.Tree)).AddReferences(api);
        return sources.SelectMany(group => CheckAssembly(group, api, runtime))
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
            string manifestPath = Path.Combine(root, "Packages", folder, "package.json");
            if (!File.Exists(manifestPath)) continue;
            using var manifest = JsonDocument.Parse(File.ReadAllText(manifestPath));
            if (manifest.RootElement.TryGetProperty("name", out var name) && name.GetString() == package.Name)
                folders.Add(folder);
        }
        return folders;
    }

    static bool IsProjectSource(string path, HashSet<string> embedded)
    {
        if (!path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)) return false;
        string[] parts = path.Split('/');
        return parts[0] == "Assets" || (parts.Length >= 3 && parts[0] == "Packages" && embedded.Contains(parts[1]));
    }

    // Declaration-only binding inputs for the pinned migration sites on SDK-only runners.
    const string CameraMigrationApi = """
        namespace Unity.Cinemachine {
            public class CinemachineBrain {}
            public class CinemachineCamera {}
            public class CinemachinePositionComposer {}
            public struct LensSettings {
                public static LensSettings Default;
                public enum OverrideModes { Orthographic }
            }
        }
        """;
    const string InputMigrationApi = """
        namespace UnityEngine.InputSystem {
            public class Mouse { public static Mouse current; }
            public class Touchscreen { public static Touchscreen current; }
            public enum TouchPhase { Ended }
        }
        namespace UnityEngine.InputSystem.EnhancedTouch {
            public struct Touch { public static Touch[] activeTouches; }
            public static class EnhancedTouchSupport { public static void Enable() {} }
        }
        """;
    static readonly Lazy<CSharpCompilation> PackageApi = new(() => Compile("PackageApi",
        PackageSources("/opt/sandspire-libs/unity-builtin/BuiltInPackages/com.unity.cinemachine/Runtime",
            CameraMigrationApi).Concat(
        PackageSources("/opt/sandspire-libs/unity-src/com.unity.inputsystem@1.20.1/InputSystem/Runtime",
            InputMigrationApi))));

    static IEnumerable<SyntaxTree> PackageSources(string directory, string migrationApi)
    {
        var files = Directory.Exists(directory) ? Directory.GetFiles(directory, "*.cs", SearchOption.AllDirectories)
            : [];
        return files.Length == 0 ? [CSharpSyntaxTree.ParseText(migrationApi)] : files.Select(Parse);
    }
    const string Modules = "/opt/sandspire-libs/unity-builtin/Managed/UnityEngine";
    const string Json = "/opt/sandspire-libs/unity-src/com.unity.nuget.newtonsoft-json@3.2.2/" +
        "Runtime/Newtonsoft.Json.dll";
    static readonly Lazy<MetadataReference[]> BindingReferences = new(() => Determinism.RuntimeReferences().Concat(
        (Directory.Exists(Modules) ? Directory.GetFiles(Modules, "UnityEngine.*Module.dll") : [])
        .Append(Json).Where(File.Exists).Select(file => MetadataReference.CreateFromFile(file))).ToArray());

    static SyntaxTree Parse(string file) => CSharpSyntaxTree.ParseText(File.ReadAllText(file), path: file);

    static CSharpCompilation Compile(string owner, IEnumerable<SyntaxTree> trees) =>
        CSharpCompilation.Create(owner, trees, BindingReferences.Value,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

    static IEnumerable<Diagnostic> CheckAssembly(IGrouping<string, (SyntaxTree Tree, string Path)> sources,
        MetadataReference packages, CSharpCompilation runtime)
    {
        var compilation = sources.Key == runtime.AssemblyName ? runtime :
            Compile(sources.Key, sources.Select(s => s.Tree)).AddReferences(packages);
        if (sources.Key == "Editor") compilation = compilation.AddReferences(runtime.ToMetadataReference());
        return sources.SelectMany(s => CheckFile(compilation, s.Tree, s.Path, sources.Key));
    }

    static IEnumerable<Diagnostic> CheckFile(CSharpCompilation compilation, SyntaxTree tree, string path, string owner)
    {
        var text = tree.GetText();
        var syntax = tree.GetRoot();
        var reported = new HashSet<(LinePosition Position, string Namespace)>();
        foreach (var variant in BranchVariants(text, syntax).Prepend(syntax))
        foreach (var (position, name, reason) in FindUses(variant, owner, path,
            compilation.ReplaceSyntaxTree(tree, variant.SyntaxTree).GetSemanticModel(variant.SyntaxTree)))
            if (reported.Add((position, name)))
                yield return new Diagnostic(path, position.Line + 1, owner, name, reason);
    }

    static IEnumerable<SyntaxNode> BranchVariants(SourceText text, SyntaxNode syntax)
    {
        // Force each branch along with its enclosing branches, keeping other groups at their original settings.
        var groups = new Stack<List<TextChange>>();
        var directives = syntax.DescendantTrivia().Select(trivia => trivia.GetStructure());
        foreach (var directive in directives)
        {
            if (directive is IfDirectiveTriviaSyntax) groups.Push(new List<TextChange>());
            switch (directive)
            {
                case ConditionalDirectiveTriviaSyntax condition:
                    var siblings = groups.Peek();
                    CloseBranch(siblings);
                    siblings.Add(new TextChange(condition.Condition.Span, "true"));
                    if (!condition.IsActive || !condition.BranchTaken) yield return ParseVariant(text, groups);
                    break;
                case ElseDirectiveTriviaSyntax alternative:
                    CloseBranch(groups.Peek());
                    if (!alternative.IsActive || !alternative.BranchTaken) yield return ParseVariant(text, groups);
                    break;
                case EndIfDirectiveTriviaSyntax:
                    groups.Pop();
                    break;
            }
        }
    }

    static void CloseBranch(List<TextChange> siblings)
    {
        if (siblings.Count > 0) siblings[^1] = new TextChange(siblings[^1].Span, "false");
    }

    static SyntaxNode ParseVariant(SourceText text, Stack<List<TextChange>> groups) =>
        CSharpSyntaxTree.ParseText(text.WithChanges(groups.Reverse().SelectMany(changes => changes))).GetRoot();

    static IEnumerable<(LinePosition Position, string Name, string Reason)> FindUses(SyntaxNode syntax,
        string owner, string path, SemanticModel model)
    {
        foreach (var node in syntax.DescendantNodes())
        {
            if (!IsChainRoot(node)) continue;
            string name = BoundName(model, node);
            if (name == null) continue;
            var restriction = Restrictions.FirstOrDefault(r => name == r.Name ||
                name.StartsWith(r.Name + ".", StringComparison.Ordinal));
            if (restriction.Name == null) continue;
            string reason = Rejection(owner, restriction.Owners, restriction.Phase);
            if (reason == null) continue;
            if (LegacyUse(model, node, (path, owner), name)) continue;
            yield return (node.GetLocation().GetLineSpan().StartLinePosition, restriction.Name, reason);
        }
    }

    static string BoundName(SemanticModel model, SyntaxNode node)
    {
        var symbol = model.GetSymbolInfo(node).Symbol;
        if (symbol is INamespaceOrTypeSymbol) return symbol.ToDisplayString();
        if (symbol is { IsStatic: true, ContainingType: { } type }) return type + "." + symbol.Name;
        if (symbol != null && node is not MemberAccessExpressionSyntax) return null;
        return node switch
        {
            MemberAccessExpressionSyntax access => Append(BoundName(model, access.Expression), access.Name),
            QualifiedNameSyntax name => Append(BoundName(model, name.Left), name.Right),
            AliasQualifiedNameSyntax name when name.Alias.Identifier.Text == "global" => name.Name.Identifier.ValueText,
            AliasQualifiedNameSyntax name =>
                Append(model.GetAliasInfo(name.Alias)?.Target.ToDisplayString(), name.Name),
            SimpleNameSyntax name => name.Identifier.ValueText,
            _ => null
        };
    }

    const string Camera = "Unity.Cinemachine";
    const string Input = "UnityEngine.InputSystem";
    const string Touch = Input + ".EnhancedTouch";

    static bool LegacyUse(SemanticModel model, SyntaxNode node, (string Path, string Owner) source, string name)
    {
        var p = node.GetLocation().GetLineSpan().StartLinePosition;
        var usings = node.SyntaxTree.GetCompilationUnitRoot().Usings;
        var (type, method, symbol) = source switch
        {
            ("Assets/Editor/ProjectSetup.cs", "Editor") when HasImport(usings, 2, $"using {Camera};") =>
                ("ProjectSetup", "BuildAll", CameraSite(p)),
            ("Assets/Scripts/HeroController.cs", "Assembly-CSharp") when HasHeroImports(usings) =>
                ("HeroController", p.Line == 42 ? "OnEnable" : "ReadInput", InputSite(p)),
            _ => (null, null, null)
        };
        var bound = model.GetSymbolInfo(node).Symbol;
        if (name != symbol || bound == null) return false;
        if (node.Parent is UsingDirectiveSyntax directive) return usings.Contains(directive);
        return bound.ContainingAssembly?.Name == "PackageApi" && MatchesLegacySyntax(node, p.Line + 1, type) &&
            MatchesLegacyMethod(model.GetEnclosingSymbol(node.SpanStart), type, method);
    }

    static bool MatchesLegacyMethod(ISymbol symbol, string type, string method) =>
        symbol is IMethodSymbol
            { MethodKind: MethodKind.Ordinary, Arity: 0, Parameters.Length: 0 } declaration &&
            declaration.ContainingType.ToDisplayString() == type && declaration.Name == method;

    static bool MatchesLegacySyntax(SyntaxNode node, int line, string type) =>
        type == "ProjectSetup" ? MatchesCameraSyntax(node, line) : MatchesInputSyntax(node, line);

    static bool MatchesInputSyntax(SyntaxNode node, int line) => line switch
    {
        43 => node.Parent?.ToString() == "EnhancedTouchSupport.Enable()",
        87 => node.Parent is ForEachStatementSyntax loop && loop.Expression == node,
        91 => node.Parent?.ToString() == "t.phase == UnityEngine.InputSystem.TouchPhase.Ended",
        95 => node.Parent?.Parent?.ToString() == "mouse = Mouse.current",
        96 => node.Parent?.ToString() == "Touchscreen.current == null",
        _ => false
    };

    static bool MatchesCameraSyntax(SyntaxNode node, int line) => line switch
    {
        143 => node.Parent?.Parent?.Parent?.ToString() == "camGo.AddComponent<CinemachineBrain>",
        147 => node.Parent?.Parent?.Parent?.ToString() == "vGo.AddComponent<CinemachineCamera>",
        148 => node.Parent?.Parent?.ToString() == "lens = LensSettings.Default",
        151 => node.Parent?.ToString() == "lens.ModeOverride = LensSettings.OverrideModes.Orthographic",
        157 => node.Parent?.Parent?.Parent?.ToString() == "vGo.AddComponent<CinemachinePositionComposer>",
        _ => false
    };

    static bool HasHeroImports(SyntaxList<UsingDirectiveSyntax> usings) =>
        HasImport(usings, 5, $"using {Input};") && HasImport(usings, 6, $"using {Touch};") &&
        HasImport(usings, 7, $"using ETouch = {Touch}.Touch;");

    static string CameraSite(LinePosition p) => (p.Line + 1, p.Character + 1) switch
    {
        (2, 7) => Camera, (143, 28) => Camera + ".CinemachineBrain",
        (147, 37) => Camera + ".CinemachineCamera",
        (148, 20) => Camera + ".LensSettings.Default",
        (151, 29) => Camera + ".LensSettings.OverrideModes.Orthographic",
        (157, 35) => Camera + ".CinemachinePositionComposer",
        _ => null
    };

    static string InputSite(LinePosition p) => (p.Line + 1, p.Character + 1) switch
    {
        (5, 7) => Input, (6, 7) => Touch, (7, 16) => Touch + ".Touch",
        (43, 23) => Touch + ".EnhancedTouchSupport.Enable",
        (87, 27) => Touch + ".Touch.activeTouches",
        (91, 28) => Input + ".TouchPhase.Ended",
        (95, 21) => Input + ".Mouse.current", (96, 30) => Input + ".Touchscreen.current",
        _ => null
    };

    static bool HasImport(SyntaxList<UsingDirectiveSyntax> usings, int line, string text) =>
        usings.Any(u => u.GetLocation().GetLineSpan().StartLinePosition == new LinePosition(line - 1, 0)
            && u.ToString() == text);

    static string Rejection(string owner, string[] owners, string phase)
    {
        if (owners.Length != 0 && !owners.Contains(owner, StringComparer.Ordinal))
            return "API forbidden for this assembly";
        if (phase != null) return $"direct API deferred until {phase}";
        return owners.Length == 0 ? "API forbidden" : null;
    }

    static bool IsChainRoot(SyntaxNode node) => node switch
    {
        IdentifierNameSyntax { IsVar: true } => false,
        NameSyntax or MemberAccessExpressionSyntax =>
            node.Parent is not (NameSyntax or BaseNamespaceDeclarationSyntax) &&
            node.Parent?.IsKind(SyntaxKind.SimpleMemberAccessExpression) != true,
        _ => false
    };

    static string Append(string prefix, SimpleNameSyntax name) =>
        prefix == null ? null : prefix + "." + name.Identifier.ValueText;
}
