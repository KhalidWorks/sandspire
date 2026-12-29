using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace Sandspire.Analyzer;

public static class Determinism
{
    static readonly Lazy<MetadataReference[]> ReferenceCache = new(() => References().ToArray());

    const string GameplayPath = "Assets/_Sandspire/Runtime/Gameplay.Unity/";
    const string GameplayOwner = "Sandspire.Gameplay.Unity";

    // PR-008B preserves base coverage for these relocated sources only. Any source edit
    // restores ordinary checking. Normalize line endings for Windows and Linux checkouts.
    static readonly Dictionary<string, string> RelocatedSources = new(StringComparer.Ordinal)
    {
        ["Build/BuildShaLogger.cs"] = "519B4B5FBF7A7A66B432A31B0524E0A0625FF1CAF88FDCB68E218E03EBF0ABAE",
        ["Legacy/CameraTarget.cs"] = "E9648990544B5E3ACF04FF95B8FF326CF85EC345F5E52BBC4FAF94EE49B7EA42",
        ["Legacy/DashModel.cs"] = "8613CD9800E7D76B4307047187683C92941D51A1507D82E3F37ADACA0AE94D0E",
        ["Legacy/Haptics.cs"] = "13433A0FA2CAEE211FC227893C53AFF95CE1BFFF74CED95CAC2F0E6E1A7382D1",
        ["Legacy/HeroController.cs"] = "C2850D8707BCA18361E1D54243FFE3681BF1A54C48B8FE80663DB5699ECB7174",
        ["Legacy/HeroFrame.cs"] = "7FA9E66A022B73A7BD8CABCE3B4ED65E48A038290B504D52784792C10EA4B8F6",
        ["Legacy/HeroVisual.cs"] = "33BC4B78EE5692F5C1CC21BC8206AFAF11E1821FF43869F604D312660C63E107",
        ["Legacy/HitStopRunner.cs"] = "24B61A48E8A2F02B3FF77E18193D12B8FEB4B69BE5DB7324DA681F3A3D421501",
        ["Legacy/HudOverlay.cs"] = "5F666BBFED46B7B35E6BF07C6435D382389CC40F7EF79AA9DA7E5C26B8606818",
        ["Legacy/LegacyDashSettings.cs"] = "C5846080F88E8A730393AB94CAB8391A27A39BEC9199A498ED25C55859F427A9",
        ["Legacy/LegacyMovementTrace.cs"] = "C2C9D8A8CF4AE3C3DB820ED13F79A2A98C74D70802E85DD7F61428EAE2BB2B8C",
        ["Legacy/Metrics.cs"] = "AF37AFFC5C6CFFBB28C0B62D0A0D8AF7B625766FFE7A0789095D8955C572C45B",
        ["Legacy/SwordTrail.cs"] = "258A3433A3610771D22B01EF1F79AECB60037B5F9C251BAF069651AE5DEB8198",
        ["Legacy/Target.cs"] = "F8958DA6BE54B00DE036AE16A5026AB8CFA42BADA57CAD4674D94FCC93E2A0B0",
    };

    public sealed record Diagnostic(string Path, int Line, string Rule, string Message)
    {
        public override string ToString() => $"{Path}:{Line}: {Rule} {Message}";
    }

    public static IReadOnlyList<Diagnostic> Check(string root, string[] files,
        IEnumerable<MetadataReference> references = null, bool allowMissingUnity = false)
    {
        var sources = files.Select(file => (File: file, Owner: Analysis.Assembly(root, file)))
            .Where(s => Boundaries.Pure.Contains(s.Owner) || s.Owner == GameplayOwner)
            .ToDictionary(s => s.File, s => s.Owner, StringComparer.Ordinal);

        var trees = sources.Keys.Select(file => CSharpSyntaxTree.ParseText(File.ReadAllText(file), path: file));
        var compilation = CSharpCompilation.Create("Sandspire.Determinism", trees, references ?? ReferenceCache.Value,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var probe = MissingUnity.Probe(compilation, allowMissingUnity);
        var findings = new HashSet<Diagnostic>();
        var deferred = new List<Diagnostic>();
        var models = compilation.SyntaxTrees.Select(tree => compilation.GetSemanticModel(tree)).ToArray();
        var collections = new UnorderedEnumeration(models);
        var reboundCollections = probe == null ? null :
            new UnorderedEnumeration(probe.SyntaxTrees.Select(tree => probe.GetSemanticModel(tree)));
        foreach (var model in models)
        {
            var tree = model.SyntaxTree;
            string path = Path.GetRelativePath(root, tree.FilePath).Replace('\\', '/');
            if (IsUnchangedRelocation(tree, path, sources[tree.FilePath])) continue;
            var rebound = probe?.GetSemanticModel(tree);
            bool canDefer = sources[tree.FilePath] == GameplayOwner;
            bool checkRebound = MissingUnity.Report(model, rebound, (path, canDefer), (findings, deferred));
            var inactive = tree.GetRoot().DescendantTrivia().Where(t => t.IsKind(SyntaxKind.DisabledTextTrivia));
            foreach (var trivia in inactive)
                Report(findings, path, trivia.GetLocation(),
                    ("DET900", "inactive source requires manual review"));
            CheckTree(model, (findings, path), sources[tree.FilePath], (collections, false));
            if (checkRebound)
                CheckTree(rebound, (findings, path), sources[tree.FilePath], (reboundCollections, true));
        }
        return findings.Concat(deferred).OrderBy(f => f.Path, StringComparer.Ordinal).ThenBy(f => f.Line)
            .ThenBy(f => f.Rule, StringComparer.Ordinal).ThenBy(f => f.Message, StringComparer.Ordinal).ToArray();
    }

    static bool IsUnchangedRelocation(SyntaxTree tree, string path, string owner)
    {
        if (owner != GameplayOwner || !path.StartsWith(GameplayPath, StringComparison.Ordinal) ||
            !RelocatedSources.TryGetValue(path[GameplayPath.Length..], out string expected)) return false;
        string source = tree.GetText().ToString().ReplaceLineEndings("\n");
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(source))) == expected;
    }

    static IEnumerable<MetadataReference> References()
    {
        const string staged = "/opt/sandspire-libs/unity-builtin/Managed/UnityEngine";
        const string input = "/opt/sandspire-libs/unity-packages/1.20.1/Unity.InputSystem.dll";
        var configured = Environment.GetEnvironmentVariable("SANDSPIRE_ANALYZER_REFERENCES");
        var unity = configured == null && Directory.Exists(staged)
            ? Directory.GetFiles(staged, "UnityEngine.*Module.dll") : [];
        var extra = string.IsNullOrEmpty(configured) ? [] : configured.Split(Path.PathSeparator);
        if (configured == null && File.Exists(input)) unity = [.. unity, input];
        if (configured == null) unity = unity.Concat(UnityPackageReferences.Newtonsoft()).ToArray();
        if (extra.Any(path => !Path.IsPathFullyQualified(path) ||
            !string.Equals(Path.GetExtension(path), ".dll", StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException("Analyzer references must be absolute DLL paths.");
        return RuntimeReferences().Concat(unity.Concat(extra).Distinct(StringComparer.Ordinal)
            .OrderBy(f => f, StringComparer.Ordinal).Select(f => MetadataReference.CreateFromFile(f)));
    }

    public static IEnumerable<MetadataReference> RuntimeReferences()
    {
        var runtime = Path.GetDirectoryName(typeof(object).Assembly.Location);
        var trusted = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);
        return trusted.Where(f => Path.GetDirectoryName(f) == runtime).Distinct()
            .OrderBy(f => f, StringComparer.Ordinal)
            .Select(f => MetadataReference.CreateFromFile(f));
    }

    static void CheckTree(SemanticModel model, (HashSet<Diagnostic> Findings, string Path) output, string owner,
        (UnorderedEnumeration Collections, bool IsProbe) mode)
    {
        bool startupReader = (owner, output.Path) == (GameplayOwner, GameplayPath + "Build/BuildShaReader.cs");
        foreach (var node in model.SyntaxTree.GetRoot().DescendantNodes())
        {
            CheckSymbol(model, node, output, startupReader);
            if (mode.IsProbe && MissingUnity.UnsupportedUse(model, node) is { } reason)
                Report(output.Findings, output.Path, node.GetLocation(), ("DET901", reason));
            if (node is not (CommonForEachStatementSyntax or InvocationExpressionSyntax or QueryExpressionSyntax))
                continue;
            var operation = model.GetOperation(node);
            if (operation is IDynamicInvocationOperation ||
                operation is IForEachLoopOperation { Collection.Type.TypeKind: TypeKind.Dynamic })
                Report(output.Findings, output.Path, node.GetLocation(),
                    ("DET900", "dynamic dispatch requires manual review"));
            if (EnumeratesUnordered(mode.Collections, operation, model, (node, owner)))
                Report(output.Findings, output.Path, node.GetLocation(),
                    ("DET003", "enumeration of Dictionary or HashSet"));
        }
    }

    static bool EnumeratesUnordered(UnorderedEnumeration collections, IOperation operation, SemanticModel model,
        (SyntaxNode Node, string Owner) site) =>
        collections.Enumerates(operation) && !InCopyKeys(model, site.Node, site.Owner);

    static void CheckSymbol(SemanticModel model, SyntaxNode node,
        (HashSet<Diagnostic> Findings, string Path) output, bool startupReader)
    {
        if (node is not SimpleNameSyntax && !(startupReader && node is BaseObjectCreationExpressionSyntax))
            return;
        var symbol = model.GetSymbolInfo(node).Symbol;
        if (startupReader) symbol ??= model.GetMemberGroup(node).FirstOrDefault();
        var banned = DeterminismSymbols.Banned(symbol);
        if (startupReader) banned = StartupReaderBan(model, node, symbol, banned);
        if (banned != null)
            Report(output.Findings, output.Path, node.GetLocation(), ("DET001", $"forbidden API {banned}"));
        if (DeterminismSymbols.HashUse(symbol, node, model) && !InHashOverride(model, node))
            Report(output.Findings, output.Path, node.GetLocation(),
                ("DET002", "hashing outside GetHashCode override"));
    }
    static bool IsStartupReaderTaskUse(SemanticModel model, SyntaxNode node, ISymbol symbol)
    {
        if (node.FirstAncestorOrSelf<UsingDirectiveSyntax>() is { } directive)
            return symbol is INamespaceSymbol && directive is { Alias: null, GlobalKeyword.RawKind: 0,
                StaticKeyword.RawKind: 0, Name: { } name }
                && string.Concat(name.DescendantTokens().Select(t => t.Text)) == "System.Threading.Tasks"
                && directive.Parent!.DescendantNodes().OfType<ClassDeclarationSyntax>().Any(c => IsReader(model, c));
        while (symbol is INamespaceSymbol &&
               node.Parent is QualifiedNameSyntax or AliasQualifiedNameSyntax or MemberAccessExpressionSyntax)
            symbol = model.GetSymbolInfo(node = node.Parent).Symbol;
        return DeterminismSymbols.MetadataType(symbol as ITypeSymbol) == "global::System.Threading.Tasks.Task<TResult>"
            && IsReader(model, node.Ancestors()
                .FirstOrDefault(n => n is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax));
    }

    static bool IsReader(SemanticModel model, SyntaxNode declaration) =>
        declaration is ClassDeclarationSyntax reader && model.GetDeclaredSymbol(reader) is INamedTypeSymbol
            { ContainingType: null, IsStatic: true, MetadataName: "BuildShaReader" } adapter
        && adapter.ContainingNamespace.ToDisplayString() == "Sandspire.Gameplay.Unity.Build";

    static string StartupReaderBan(SemanticModel model, SyntaxNode node, ISymbol symbol, string banned)
    {
        if (banned == "System.Threading" && IsStartupReaderTaskUse(model, node, symbol)) return null;
        var receiver = node.Parent is MemberAccessExpressionSyntax access && access.Name == node ? access.Expression
            : node.Parent is MemberBindingExpressionSyntax
                ? node.FirstAncestorOrSelf<ConditionalAccessExpressionSyntax>()?.Expression : null;
        return symbol is IMethodSymbol { ContainingType.SpecialType: SpecialType.System_Object } && receiver != null
            && DeterminismSymbols.MetadataType(model.GetTypeInfo(receiver).Type) is
                "global::System.Threading.Tasks.Task<TResult>" or "global::System.Threading.Tasks.Task"
            ? "System.Threading" : banned;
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
