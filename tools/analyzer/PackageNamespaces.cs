using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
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

    static readonly Lazy<MetadataReference[]> ReferenceCache = new(() => References().ToArray());

    public static IReadOnlyList<Diagnostic> Check(string root, IEnumerable<string> files,
        IEnumerable<MetadataReference> references = null)
    {
        root = Path.GetFullPath(root);
        var embedded = EmbeddedFolders(root);
        var sources = files.Select(file => Path.GetFullPath(file, root)).Distinct(StringComparer.Ordinal)
            .Select(file => (File: file, Path: Path.GetRelativePath(root, file).Replace('\\', '/')))
            .Where(source => IsProjectSource(source.Path, embedded))
            .GroupBy(source => Analysis.Assembly(root, source.File), StringComparer.Ordinal);
        return sources.SelectMany(group => CheckOwner(group.Key, group.Select(s => (s.File, s.Path)),
                references ?? ReferenceCache.Value))
            .OrderBy(d => d.Path, StringComparer.Ordinal).ThenBy(d => d.Line)
            .ThenBy(d => d.Namespace, StringComparer.Ordinal).ThenBy(d => d.Reason, StringComparer.Ordinal).ToArray();
    }

    static IEnumerable<MetadataReference> References()
    {
        const string staged = "/opt/sandspire-libs/unity-builtin/Managed/UnityEngine";
        string configured = Environment.GetEnvironmentVariable("SANDSPIRE_ANALYZER_REFERENCES");
        var files = configured?.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            ?? (Directory.Exists(staged) ? Directory.GetFiles(staged, "UnityEngine.*Module.dll") : []);
        return Determinism.RuntimeReferences().Concat(files.Distinct(StringComparer.Ordinal)
            .OrderBy(file => file, StringComparer.Ordinal).Select(file => MetadataReference.CreateFromFile(file)));
    }

    static IEnumerable<Diagnostic> CheckOwner(string owner, IEnumerable<(string File, string Path)> sources,
        IEnumerable<MetadataReference> references)
    {
        var trees = sources.ToDictionary(s => CSharpSyntaxTree.ParseText(File.ReadAllText(s.File), path: s.File),
            s => s.Path);
        var compilation = CSharpCompilation.Create(owner, trees.Keys, references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        foreach (var (tree, path) in trees)
        {
            var reported = new HashSet<(LinePosition Position, string Name)>();
            var variants = BranchVariants(tree.GetText(), tree.GetRoot()).Select(n => n.SyntaxTree).Prepend(tree);
            var uses = variants.SelectMany(variant => FindUses(
                (variant == tree ? compilation : compilation.ReplaceSyntaxTree(tree, variant))
                .GetSemanticModel(variant), owner, path));
            foreach (var (position, name, reason) in uses)
                if (reported.Add((position, name)))
                    yield return new Diagnostic(path, position.Line + 1, owner, name, reason);
        }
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

    static IEnumerable<(LinePosition Position, string Name, string Reason)> FindUses(
        SemanticModel model, string owner, string path)
    {
        var syntax = model.SyntaxTree.GetRoot();
        var legacy = LegacyScope(syntax, owner, path);
        var reported = new HashSet<(int Start, string Name)>();
        foreach (var node in syntax.DescendantNodes().Where(IsReference))
        {
            var anchor = node.AncestorsAndSelf().TakeWhile(IsNameChain).Last();
            string explicitName = node == anchor && IsChainRoot(node) ? DottedName(node) : null;
            var symbol = model.GetSymbolInfo(node).Symbol;
            string boundName = BoundNamespace(symbol, node, legacy.Package);
            foreach (var (name, owners, phase) in Restrictions.Where(r =>
                Matches(explicitName, r.Name) || Matches(boundName, r.Name)))
            {
                string reason = Rejection(owner, owners, phase);
                if (reason == null || IsLegacyUse(node, name, legacy, symbol)) continue;
                if (reported.Add((anchor.SpanStart, name)))
                    yield return (anchor.GetLocation().GetLineSpan().StartLinePosition, name, reason);
            }
        }
    }

    static bool IsReference(SyntaxNode node) => IsNameChain(node) &&
        node.Parent is not (NameEqualsSyntax or NameColonSyntax or BaseNamespaceDeclarationSyntax) &&
        !node.Ancestors().TakeWhile(IsNameChain).Any(n => n.Parent is BaseNamespaceDeclarationSyntax);

    static bool IsNameChain(SyntaxNode node) => node is NameSyntax or MemberAccessExpressionSyntax;

    static string BoundNamespace(ISymbol symbol, SyntaxNode node, string package)
    {
        if (node is IdentifierNameSyntax { IsVar: true } && symbol?.Name != "var") return null;
        var resolved = SymbolNamespace(symbol);
        if (resolved != null || symbol is ILocalSymbol or IParameterSymbol) return resolved;
        if (package == null || node is not SimpleNameSyntax name) return null;
        string names = package == "Unity.Cinemachine"
            ? "CinemachineBrain CinemachineCamera CinemachinePositionComposer LensSettings"
            : "EnhancedTouchSupport ETouch Mouse Touchscreen";
        return names.Split(' ').Contains(name.Identifier.ValueText) ? package : null;
    }

    static string SymbolNamespace(ISymbol symbol) => symbol switch
    {
        INamespaceSymbol space => space.ToDisplayString(),
        ITypeSymbol { TypeKind: TypeKind.Error } => null,
        INamedTypeSymbol type => type.ContainingNamespace.ToDisplayString(),
        IMethodSymbol method => (method.ReducedFrom ?? method).ContainingType?.ContainingNamespace.ToDisplayString(),
        IFieldSymbol or IPropertySymbol or IEventSymbol => symbol.ContainingType?.ContainingNamespace.ToDisplayString(),
        _ => null
    };

    static bool Matches(string candidate, string name) =>
        candidate == name || candidate?.StartsWith(name + ".", StringComparison.Ordinal) == true;

    // Audit complete method tokens so that inferred receivers and extra occurrences stay covered
    // even when the pinned Unity package assemblies are unavailable to the local analyzer.
    static (string Package, SyntaxNode[] Sites) LegacyScope(SyntaxNode syntax, string owner, string path)
    {
        var contract = (path, owner) switch
        {
            ("Assets/Editor/ProjectSetup.cs", "Editor") => ("ProjectSetup", "Unity.Cinemachine",
                new[] { ("BuildAll", "1C08CEDF7866D017DD1D601B32325FDF97B014C3AAE802A0C0813D230E392F6A") },
                new[] { "usingUnity.Cinemachine;" }),
            ("Assets/Scripts/HeroController.cs", "Assembly-CSharp") => ("HeroController", "UnityEngine.InputSystem",
                new[] {
                    ("OnEnable", "166D8583C1C309925AA8243B7A306FE48B4B41DE69264878C0B5F545A01800B4"),
                    ("ReadInput", "5FB3A6A6015BE6B1CA54F5D6004581E4B178C5D5D0DBDE57F100BB25E147CB1C") },
                new[] { "usingUnityEngine.InputSystem;", "usingUnityEngine.InputSystem.EnhancedTouch;",
                    "usingETouch=UnityEngine.InputSystem.EnhancedTouch.Touch;" }),
            _ => default
        };
        if (contract.Item1 == null || syntax is not CompilationUnitSyntax unit) return default;
        var (type, package, methods, imports) = contract;
        var declarations = unit.Members.OfType<ClassDeclarationSyntax>().Where(c => c.Identifier.Text == type)
            .SelectMany(c => c.Members.OfType<MethodDeclarationSyntax>()).ToArray();
        var bodies = methods.Select(m => AuditedMethod(declarations, m)).OfType<SyntaxNode>().ToArray();
        if (bodies.Length != methods.Length) return (package, []);
        var directives = imports.Select(import => unit.Usings.FirstOrDefault(u => Tokens(u, "") == import))
            .OfType<SyntaxNode>().ToArray();
        if (directives.Length != imports.Length) return (package, []);
        return (package, bodies.Concat(directives).ToArray());
    }

    static MethodDeclarationSyntax AuditedMethod(MethodDeclarationSyntax[] declarations,
        (string Name, string Hash) contract)
    {
        var matches = declarations.Where(d => d.Identifier.Text == contract.Name).Take(2).ToArray();
        return matches.Length == 1 && Fingerprint(matches[0]) == contract.Hash ? matches[0] : null;
    }

    static string Tokens(SyntaxNode node, string separator) =>
        string.Join(separator, node.DescendantTokens().Select(token => token.Text));

    static string Fingerprint(SyntaxNode node) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Tokens(node, "\u001f"))));

    static bool IsLegacyUse(SyntaxNode node, string name, (string Package, SyntaxNode[] Sites) legacy,
        ISymbol symbol) => name == legacy.Package && node.AncestorsAndSelf().Any(legacy.Sites.Contains) &&
        (SymbolNamespace(symbol) == null || symbol is INamespaceSymbol || IsAuditedSymbol(name, symbol));

    static bool IsAuditedSymbol(string package, ISymbol symbol)
    {
        string names = package == "Unity.Cinemachine"
            ? "CinemachineBrain CinemachineCamera CinemachinePositionComposer LensSettings LensSettings.Default " +
              "LensSettings.OrthographicSize LensSettings.NearClipPlane " +
              "LensSettings.FarClipPlane LensSettings.ModeOverride " +
              "LensSettings.OverrideModes OverrideModes.Orthographic CinemachineCamera.Lens CinemachineCamera.Follow " +
              "CinemachinePositionComposer.CameraDistance CinemachinePositionComposer.Damping " +
              "CinemachinePositionComposer.Composition ScreenComposerSettings.ScreenPosition"
            : "EnhancedTouch.Touch EnhancedTouch.EnhancedTouchSupport EnhancedTouch.EnhancedTouchSupport.Enable " +
              "EnhancedTouch.Touch.activeTouches EnhancedTouch.Touch.phase EnhancedTouch.Touch.screenPosition " +
              "EnhancedTouch.Touch.startScreenPosition EnhancedTouch.Touch.time TouchPhase TouchPhase.Ended " +
              "Mouse Mouse.current Mouse.leftButton Touchscreen Touchscreen.current Pointer.position " +
              "InputControl.ReadValue Controls.ButtonControl.wasPressedThisFrame " +
              "Controls.ButtonControl.wasReleasedThisFrame";
        string space = SymbolNamespace(symbol);
        if (!Matches(space, package)) return false;
        string prefix = space == package ? "" : space[(package.Length + 1)..] + ".";
        string type = symbol.ContainingType == null ? "" : symbol.ContainingType.Name + ".";
        return names.Split(' ').Contains(prefix + type + symbol.Name);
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
