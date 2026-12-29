using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Diagnostic = Microsoft.CodeAnalysis.Diagnostic;
using BindingFinding = Sandspire.Analyzer.Determinism.Diagnostic;

namespace Sandspire.Analyzer;

internal static class MissingUnity
{
    const string ProbeAssembly = "Sandspire.UnityBindingProbe";
    static readonly Lazy<MetadataReference> Surface = new(CreateSurface);

    internal static CSharpCompilation Probe(CSharpCompilation compilation, bool hosted)
    {
        var references = compilation.References.Select(compilation.GetAssemblyOrModuleSymbol).ToArray();
        var invalid = compilation.GetDeclarationDiagnostics().FirstOrDefault(d =>
            d.Severity == DiagnosticSeverity.Error && d.Location == Location.None);
        if (invalid != null)
            throw new InvalidDataException("Invalid analyzer metadata reference: " + invalid);
        if (!hosted || references.OfType<IAssemblySymbol>().Any(symbol =>
            HasUnityMetadata(symbol.Name)))
            return null;
        if (references.OfType<IAssemblySymbol>().Any(symbol => symbol.Name == ProbeAssembly))
            throw new InvalidDataException("Analyzer references contain the reserved binding probe assembly.");
        return compilation.AddReferences(Surface.Value);
    }

    static bool HasUnityMetadata(string name) => name is "UnityEngine" or "Unity.InputSystem" ||
        name.StartsWith("UnityEngine.", StringComparison.Ordinal) && name.EndsWith("Module", StringComparison.Ordinal);

    static MetadataReference CreateSurface()
    {
        var tree = CSharpSyntaxTree.ParseText(UnityBindingSurface.Surface);
        var compilation = CSharpCompilation.Create(ProbeAssembly, [tree],
            Determinism.RuntimeReferences(), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var image = new MemoryStream();
        var result = compilation.Emit(image);
        if (!result.Success) throw new InvalidOperationException(string.Join("\n", result.Diagnostics));
        return MetadataReference.CreateFromImage(image.ToArray());
    }

    internal static bool Report(SemanticModel model, SemanticModel probe, (string Path, bool CanDefer) site,
        (HashSet<BindingFinding> Fatal, List<BindingFinding> Deferred) output)
    {
        var original = model.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
        // A strict owner with original errors already fails. Clean owners still need rebound checks:
        // a source symbol from another owner can carry an error type without a local compiler diagnostic.
        if (!site.CanDefer && original.Length != 0) probe = null;
        string path = site.Path;
        var checkedErrors = probe?.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error ||
            d.Id is "CS0435" or "CS0436" or "CS0437").ToArray() ?? [];
        var originalKeys = original.Select(Key).ToHashSet();
        var checkedSites = checkedErrors.Select(d => d.Location.SourceSpan).ToHashSet();

        foreach (var diagnostic in original)
        {
            if (site.CanDefer && probe != null && !checkedSites.Contains(diagnostic.Location.SourceSpan) &&
                HasUnityOrigin(probe, diagnostic))
                output.Deferred.Add(At(path, diagnostic, "DET902", " requires Unity metadata: "));
            else
                output.Fatal.Add(FatalAt(path, diagnostic, probe != null));
        }
        // An error type or namespace suppresses downstream compiler diagnostics. Check those uses too.
        foreach (var diagnostic in checkedErrors.Where(d => !originalKeys.Contains(Key(d))))
            output.Fatal.Add(At(path, diagnostic, "DET901", " "));
        return probe != null;
    }

    internal static string UnsupportedUse(SemanticModel probe, SyntaxNode node)
    {
        if (node is UsingDirectiveSyntax import && import.GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword) &&
            import.NamespaceOrType.DescendantNodesAndSelf().OfType<NameSyntax>()
                .Any(name => ContainsSurface(probe.GetSymbolInfo(name).Symbol)))
            return "global Unity imports require pinned references";
        return UnityApiNames.HasUncertainBinding(probe, node) ? "Unity-dependent use requires pinned references"
            : null;
    }

    static bool HasUnityOrigin(SemanticModel probe, Diagnostic diagnostic)
    {
        var node = probe.SyntaxTree.GetRoot().FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
        if (diagnostic.Id is "CS0161" or "CS1983")
            return node is MethodDeclarationSyntax method && method.Modifiers.Any(SyntaxKind.AsyncKeyword) &&
                FromSurface(probe.GetTypeInfo(method.ReturnType).Type);
        // A missing Unity type inside the delegate can prevent target typing the lambda.
        // Require the exact coalescing form, a successfully rebound expression, and a
        // delegate type that flows from the authored Unity surface.
        if (diagnostic.Id == "CS0019" && node is BinaryExpressionSyntax coalesce &&
            coalesce.IsKind(SyntaxKind.CoalesceExpression) && IsLambda(coalesce.Right))
            return UnityApiNames.GameplayValue(probe.GetTypeInfo(coalesce.Left).Type) &&
                !probe.GetDiagnostics(coalesce.Span).Any(d => d.Severity == DiagnosticSeverity.Error);
        return IsNameError(diagnostic.Id) && node is (NameSyntax or MemberAccessExpressionSyntax) &&
            HasBoundName(probe, node);
    }
    static bool IsLambda(ExpressionSyntax expression)
    {
        while (expression is ParenthesizedExpressionSyntax parenthesized)
            expression = parenthesized.Expression;
        return expression is LambdaExpressionSyntax;
    }

    static bool IsNameError(string id) => id is "CS0103" or "CS0234" or "CS0246" or "CS0400" or "CS0426" or "CS1061";

    static bool HasBoundName(SemanticModel probe, SyntaxNode node)
    {
        if (node.FirstAncestorOrSelf<UsingDirectiveSyntax>() is { } import)
            return !import.GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword) &&
                FromSurface(probe.GetSymbolInfo(import.NamespaceOrType).Symbol);
        // A known prefix does not establish the origin of an unknown qualified name.
        while (node.Parent is QualifiedNameSyntax or AliasQualifiedNameSyntax or MemberAccessExpressionSyntax)
            node = node.Parent;
        if (UnityApiNames.HasUncertainBinding(probe, node)) return false;
        if (node.Parent is AttributeSyntax attribute)
            return FromSurface(probe.GetSymbolInfo(attribute).Symbol);
        if (node.Parent is InvocationExpressionSyntax call && call.Expression == node)
            return FromSurface(probe.GetSymbolInfo(call).Symbol);
        return FromSurface(probe.GetSymbolInfo(node).Symbol);
    }

    internal static bool ContainsSurface(ISymbol symbol) => symbol is INamespaceSymbol ns
        ? ns.ConstituentNamespaces.Any(FromSurfaceAssembly)
        : FromSurface(symbol);
    static bool FromSurfaceAssembly(ISymbol symbol) => symbol.ContainingAssembly?.Name == ProbeAssembly;

    internal static bool FromSurface(ISymbol symbol)
    {
        if (symbol is INamespaceSymbol ns)
            return ns.ConstituentNamespaces.Length != 0 && ns.ConstituentNamespaces.All(FromSurfaceAssembly);
        return symbol is not (null or IErrorTypeSymbol) && FromSurfaceAssembly(symbol);
    }

    static (string, Microsoft.CodeAnalysis.Text.TextSpan, string) Key(Diagnostic diagnostic) =>
        (diagnostic.Id, diagnostic.Location.SourceSpan, diagnostic.GetMessage());
    static BindingFinding At(string path, Diagnostic diagnostic, string rule, string separator) =>
        new(path, Line(diagnostic), rule, diagnostic.Id + separator + diagnostic.GetMessage());
    static BindingFinding FatalAt(string path, Diagnostic diagnostic, bool includeId) => includeId
        ? At(path, diagnostic, "DET901", " ") : new(path, Line(diagnostic), "DET901", diagnostic.GetMessage());
    static int Line(Diagnostic diagnostic) => diagnostic.Location.GetLineSpan().StartLinePosition.Line + 1;

    internal const string AsyncSurface = """
        namespace UnityEngine
        {
            public class YieldInstruction { }
            public class AsyncOperation : YieldInstruction { }
            [AsyncMethodBuilder(typeof(Awaitable.AwaitableAsyncMethodBuilder))]
            public sealed class Awaitable
            {
                private Awaitable() { }
                public static Awaitable FromAsyncOperation(AsyncOperation op, CancellationToken cancellationToken =
                    default) => throw null;
                public static MainThreadAwaitable MainThreadAsync() => throw null;
                public Awaiter GetAwaiter() => throw null;

                public struct Awaiter : INotifyCompletion
                {
                    private readonly Awaitable state;
                    public bool IsCompleted => throw null;
                    public void OnCompleted(System.Action continuation) => throw null;
                    public void GetResult() => throw null;
                }

                public struct AwaitableAsyncMethodBuilder
                {
                    public static AwaitableAsyncMethodBuilder Create() => throw null;
                    public Awaitable Task => throw null;
                    public void Start<T>(ref T stateMachine) where T : IAsyncStateMachine => throw null;
                    public void SetStateMachine(IAsyncStateMachine stateMachine) => throw null;
                    public void SetException(Exception exception) => throw null;
                    public void SetResult() => throw null;
                    public void AwaitOnCompleted<A, T>(ref A awaiter, ref T stateMachine)
                        where A : INotifyCompletion where T : IAsyncStateMachine => throw null;
                    public void AwaitUnsafeOnCompleted<A, T>(ref A awaiter, ref T stateMachine)
                        where A : ICriticalNotifyCompletion where T : IAsyncStateMachine => throw null;
                }
            }
            public struct MainThreadAwaitable : INotifyCompletion
            {
                private readonly SynchronizationContext context;
                public MainThreadAwaitable GetAwaiter() => throw null;
                public bool IsCompleted => throw null;
                public void OnCompleted(Action continuation) => throw null;
                public void GetResult() => throw null;
            }
        }
        """ + "\n";
}
