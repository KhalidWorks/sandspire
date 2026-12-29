using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using static Sandspire.Analyzer.MissingUnity;

namespace Sandspire.Analyzer;

internal static class UnityApiNames
{
    internal static bool HasUncertainBinding(SemanticModel model, SyntaxNode node)
    {
        if (node is IdentifierNameSyntax { IsVar: true, Parent: VariableDeclarationSyntax declaration } &&
            declaration.Type == node) return false;
        if (node is SimpleNameSyntax name && (IsProbeDetail(model.GetSymbolInfo(name).Symbol) ||
            IsUnqualified(name) && UncertainLookup(model, name))) return true;
        if (node is InvocationExpressionSyntax call && UncertainOverload(model, call)) return true;
        return node is ExpressionSyntax expression && UncertainExpression(model, expression);
    }
    static bool IsProbeDetail(ISymbol symbol) => FromSurface(symbol) && symbol is INamedTypeSymbol
        { Name: "MainThreadAwaitable" or "Awaiter" or "AwaitableAsyncMethodBuilder" };
    static bool UncertainExpression(SemanticModel model, ExpressionSyntax expression) =>
        expression.Parent is PatternSyntax || SyntaxFacts.IsInTypeOnlyContext(expression)
            ? UncertainTypeUse(model, expression)
            : UncertainMethodGroup(model, expression) || UncertainValueUse(model, expression);

    // Type-only patterns can depend on Unity even when the input has a BCL type.
    static bool UncertainTypeUse(SemanticModel model, ExpressionSyntax expression)
    {
        var type = model.GetTypeInfo(expression).Type;
        if (!DependsOnUnity(type) || IsNamePosition(expression.Parent)) return false;
        return expression.Parent switch
        {
            BaseTypeSyntax => type.Name is not ("MonoBehaviour" or "ScriptableObject") || !FromSurface(type),
            TypeArgumentListSyntax args => !KnownTypeArgument(model.GetSymbolInfo(args.Parent).Symbol),
            ForEachStatementSyntax loop => !KnownTouchEnumeration(model, loop),
            _ => true
        };
    }

    static bool IsNamePosition(SyntaxNode context) => context is
        QualifiedNameSyntax or AliasQualifiedNameSyntax or UsingDirectiveSyntax or AttributeSyntax or
        VariableDeclarationSyntax or ParameterSyntax or MethodDeclarationSyntax or
        TypeOfExpressionSyntax or ObjectCreationExpressionSyntax;

    static bool KnownTypeArgument(ISymbol symbol) => FromSurface(symbol) &&
        symbol is IMethodSymbol { ContainingType.Name: "GameObject", Name: "AddComponent" };

    static bool UncertainValueUse(SemanticModel model, ExpressionSyntax expression)
    {
        var types = model.GetTypeInfo(expression);
        if (!DependsOnUnity(types.Type) && !DependsOnUnity(types.ConvertedType)) return false;
        if (expression is BaseObjectCreationExpressionSyntax && !KnownConstruction(model, expression)) return true;
        var symbol = model.GetSymbolInfo(expression).Symbol;
        if (symbol is INamespaceOrTypeSymbol or IDiscardSymbol || model.GetAliasInfo(expression) != null) return false;
        return !SupportedConsumer(model, expression);
    }
    static bool IsUnqualified(SimpleNameSyntax name) => name.Parent switch
    {
        QualifiedNameSyntax qualified => qualified.Left == name,
        AliasQualifiedNameSyntax or MemberBindingExpressionSyntax => false,
        MemberAccessExpressionSyntax access => access.Expression == name,
        _ => true
    };

    static bool UncertainLookup(SemanticModel model, SimpleNameSyntax name)
    {
        if (model.GetAliasInfo(name) != null) return false;
        var symbol = model.GetSymbolInfo(name).Symbol;
        if (symbol == null || FromSurface(symbol)) return false;
        var scope = model.GetEnclosingSymbol(name.SpanStart);
        if (symbol is IMethodSymbol { MethodKind: MethodKind.Constructor } ctor) symbol = ctor.ContainingType;
        return CanBeShadowed(symbol) && !DeclaredInScope(scope, symbol) &&
            (EnclosingUnityBase(scope) && !KnownImport(symbol as INamedTypeSymbol) ||
             ConflictingImport(model, name, scope, symbol));
    }
    static bool CanBeShadowed(ISymbol symbol) => symbol is
        INamedTypeSymbol or IMethodSymbol { MethodKind: not MethodKind.LocalFunction } or
        IFieldSymbol or IPropertySymbol or IEventSymbol;

    static bool DeclaredInScope(ISymbol scope, ISymbol symbol) => scope?.ContainingType is { } type &&
        (SymbolEqualityComparer.Default.Equals(type, symbol) ||
         SymbolEqualityComparer.Default.Equals(type, symbol.ContainingType));
    static bool EnclosingUnityBase(ISymbol scope)
    {
        for (var type = scope?.ContainingType; type != null; type = type.ContainingType)
            if (UnityBase(type)) return true;
        return false;
    }
    static bool ConflictingImport(SemanticModel model, SimpleNameSyntax name, ISymbol scope, ISymbol symbol)
    {
        var imports = SurfaceImports(model, name);
        if (symbol is not INamedTypeSymbol type) return imports.Any(i => i is INamedTypeSymbol);
        return !KnownImport(type) && imports.Any() &&
            !SymbolEqualityComparer.Default.Equals(scope?.ContainingNamespace, type.ContainingNamespace);
    }
    static IEnumerable<ISymbol> SurfaceImports(SemanticModel model, SyntaxNode node) =>
        model.GetImportScopes(node.SpanStart).SelectMany(scope => scope.Imports)
            .Select(import => import.NamespaceOrType).Where(ContainsSurface);
    static bool UncertainOverload(SemanticModel model, InvocationExpressionSyntax call)
    {
        var method = model.GetSymbolInfo(call).Symbol as IMethodSymbol;
        if (method?.ReducedFrom != null && SurfaceImports(model, call).Any()) return true;
        if (call.Expression is SimpleNameSyntax && FromSurface(method) &&
            SurfaceImports(model, call).OfType<INamedTypeSymbol>().Any(type =>
                !SymbolEqualityComparer.Default.Equals(type, method.ContainingType))) return true;
        return model.GetMemberGroup(call.Expression).OfType<IMethodSymbol>().Any(candidate =>
            !FromSurface(candidate) && candidate.Parameters.Any(parameter => DependsOnUnity(parameter.Type)));
    }

    static bool UncertainMethodGroup(SemanticModel model, ExpressionSyntax expression) =>
        expression is SimpleNameSyntax or MemberAccessExpressionSyntax &&
        expression.Parent is not (InvocationExpressionSyntax or MemberAccessExpressionSyntax) &&
        model.GetSymbolInfo(expression).Symbol is IMethodSymbol { MethodKind: MethodKind.Ordinary } method &&
        !IsFingerEventHandler(model, expression) && (FromSurface(method) || DependsOnUnity(method.ReturnType) ||
         method.Parameters.Any(parameter => DependsOnUnity(parameter.Type)));

    static bool IsFingerEventHandler(SemanticModel model, ExpressionSyntax expression) =>
        expression.Parent is AssignmentExpressionSyntax assignment &&
        model.GetSymbolInfo(assignment.Left).Symbol is IEventSymbol evt && FromSurface(evt) &&
        evt.ContainingType.ContainingNamespace.ToDisplayString() == "UnityEngine.InputSystem.EnhancedTouch";

    // These names have no competing declarations in the pinned imports and base types.
    static bool KnownImport(INamedTypeSymbol type) => type != null && (DeterminismSymbols.MetadataType(type) is
        "global::System.Threading.Tasks.Task<TResult>" or "global::System.Func<TResult>" or
        "global::System.Exception" or "global::System.InvalidOperationException" ||
        (type.MetadataName, type.ContainingNamespace.ToDisplayString()) is
            ("BuildSha", "Sandspire.Core") or ("BuildShaReader", "Sandspire.Gameplay.Unity.Build"));

    static bool DependsOnUnity(ITypeSymbol type) => DependsOnUnity(type, new(SymbolEqualityComparer.Default));

    static bool DependsOnUnity(ITypeSymbol type, HashSet<ITypeSymbol> seen)
    {
        if (type == null || !seen.Add(type)) return false;
        if (UnityBase(type)) return true;
        return type switch
        {
            IArrayTypeSymbol array => DependsOnUnity(array.ElementType, seen),
            IPointerTypeSymbol pointer => DependsOnUnity(pointer.PointedAtType, seen),
            ITypeParameterSymbol parameter => parameter.ConstraintTypes.Any(t => DependsOnUnity(t, seen)),
            INamedTypeSymbol named => named.TypeArguments.Any(t => DependsOnUnity(t, seen)) ||
                DependsOnUnity(named.ContainingType, seen),
            _ => false
        };
    }

    static bool UnityBase(ITypeSymbol type)
    {
        for (; type != null; type = type.BaseType)
            if (FromSurface(type)) return true;
        return false;
    }

    // Admit only operations covered by the probe's partial type information.
    static bool SupportedConsumer(SemanticModel model, ExpressionSyntax expression) => expression.Parent switch
    {
        MemberAccessExpressionSyntax access when access.Name == expression => true,
        MemberAccessExpressionSyntax access when access.Expression == expression => KnownMember(model, access),
        EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax decl } }
            => KnownInitializer(model, expression, decl),
        ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax call } => KnownArgument(model, call),
        BinaryExpressionSyntax binary => KnownEnumComparison(model, binary),
        AwaitExpressionSyntax awaiter => KnownAwaiter(model.GetAwaitExpressionInfo(awaiter).GetAwaiterMethod),
        ExpressionStatementSyntax when expression is AssignmentExpressionSyntax assignment
            => IsDiscard(model, assignment),
        _ => SupportedTouchConsumer(model, expression)
    };
    static bool SupportedTouchConsumer(SemanticModel model, ExpressionSyntax expression) => expression.Parent switch
    {
        ElementAccessExpressionSyntax index when index.Expression == expression
            => FromSurface(model.GetSymbolInfo(index).Symbol),
        ForEachStatementSyntax loop when loop.Expression == expression
            => KnownTouchEnumeration(model, loop),
        AssignmentExpressionSyntax assignment => IsDiscard(model, assignment) ||
            IsFingerEventHandler(model, expression),
        _ => false
    };
    static bool KnownTouchEnumeration(SemanticModel model, ForEachStatementSyntax loop) =>
        model.GetForEachStatementInfo(loop) is { ElementConversion.IsIdentity: true } info &&
        FromSurface(info.GetEnumeratorMethod);
    static bool KnownAwaiter(IMethodSymbol method) => method is { ReducedFrom: null } && FromSurface(method);
    static bool KnownConstruction(SemanticModel model, ExpressionSyntax expression) =>
        model.GetSymbolInfo(expression).Symbol is IMethodSymbol ctor &&
        FromSurface(ctor) && ctor.ContainingType.Name == "GameObject" &&
        ctor.Parameters.Length == 1 && ctor.Parameters[0].Type.SpecialType == SpecialType.System_String;
    static bool KnownInitializer(SemanticModel model, ExpressionSyntax expression, VariableDeclarationSyntax decl)
    {
        if (!decl.Type.IsVar) return false;
        if (decl.Parent is not (LocalDeclarationStatementSyntax { UsingKeyword.RawKind: not 0 } or
            UsingStatementSyntax)) return true;
        var type = model.GetTypeInfo(expression).Type;
        return FromSurface(type) && type.Name == "UnityWebRequest";
    }

    static bool IsDiscard(SemanticModel model, AssignmentExpressionSyntax assignment) =>
        model.GetSymbolInfo(assignment.Left).Symbol is IDiscardSymbol;

    static bool KnownEnumComparison(SemanticModel model, BinaryExpressionSyntax binary)
    {
        var type = model.GetTypeInfo(binary.Left).Type;
        return binary.Kind() is SyntaxKind.EqualsExpression or SyntaxKind.NotEqualsExpression &&
            type is { TypeKind: TypeKind.Enum } && FromSurface(type) &&
            SymbolEqualityComparer.Default.Equals(type, model.GetTypeInfo(binary.Right).Type);
    }

    static bool KnownMember(SemanticModel model, MemberAccessExpressionSyntax access)
    {
        var symbol = model.GetSymbolInfo(access).Symbol;
        var type = model.GetTypeInfo(access.Expression).Type;
        if (symbol is IMethodSymbol { ReducedFrom: not null }) return false;
        return FromSurface(symbol) || symbol != null &&
            SymbolEqualityComparer.Default.Equals(symbol.ContainingType, type);
    }

    static bool KnownArgument(SemanticModel model, InvocationExpressionSyntax call) =>
        model.GetSymbolInfo(call).Symbol is IMethodSymbol
            { Name: "DontDestroyOnLoad" or "Destroy" or "FromAsyncOperation" } method && FromSurface(method);

    internal const string Surface = """
        using System;
        using System.Runtime.CompilerServices;
        using System.Threading;
        namespace UnityEngine
        {
            public class Object
            {
                public string name { get; set; }
                public static void DontDestroyOnLoad(Object target) => throw null;
                public static void Destroy(Object obj) => throw null;
                public static void Destroy(Object obj, float t) => throw null;
            }
            public class Component : Object { public GameObject gameObject => throw null; }
            public class Behaviour : Component { }
            public class MonoBehaviour : Behaviour { }
            public sealed class GameObject : Object
            {
                public GameObject(string name) => throw null;
                public T AddComponent<T>() where T : Component => throw null;
            }
            public class Debug
            {
                public static void Log(object message) => throw null;
                public static void Log(object message, Object context) => throw null;
            }
            public class ScriptableObject : Object { }
            [AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
            public sealed class CreateAssetMenuAttribute : Attribute { }
            public struct Vector2 { private float storage; }
            public struct Vector3 { private float storage; }
            public struct Touch { private int storage; }
            public struct Mathf
            {
                public static float Abs(float f) => throw null;
                public static int Abs(int value) => throw null;
                public static float Clamp01(float value) => throw null;
            }
            public static class Time
            {
                public static int frameCount => throw null;
                public static float deltaTime => throw null;
            }
            public static class Random
            {
                public static int Range(int minInclusive, int maxExclusive) => throw null;
                public static float Range(float minInclusive, float maxInclusive) => throw null;
            }
            public class Application { public static string streamingAssetsPath => throw null; }
                public sealed class Awaitable<T>
            {
                private Awaitable() { }
                public Awaiter GetAwaiter() => throw null;
                public struct Awaiter : INotifyCompletion
                {
                    private readonly Awaitable<T> state;
                    public bool IsCompleted => throw null;
                    public void OnCompleted(Action continuation) => throw null;
                    public T GetResult() => throw null;
                }
            }
        }
        """ + "\n" + AsyncSurface + """
        namespace UnityEngine.InputSystem { public enum TouchPhase { None, Began, Moved, Ended, Canceled, Stationary } }
        namespace UnityEngine.InputSystem.EnhancedTouch
        {
            public static class EnhancedTouchSupport
            {
                public static void Enable() => throw null;
                public static void Disable() => throw null;
            }
            public class Finger
            {
                internal Finger() { }
                public int index => throw null;
                public Touch currentTouch => throw null;
            }
            public struct Touch
            {
                public static Utilities.ReadOnlyArray<Touch> activeTouches => throw null;
                public static event Action<Finger> onFingerDown, onFingerMove, onFingerUp;
                public int touchId => throw null;
                public TouchPhase phase => throw null;
                public Vector2 screenPosition => throw null;
                public Vector2 startScreenPosition => throw null;
            }
        }
        namespace UnityEngine.InputSystem.Utilities
        {
            using System.Collections;
            using System.Collections.Generic;
            public struct ReadOnlyArray<T> : IReadOnlyList<T>
            {
                public int Count => throw null;
                public T this[int index] => throw null;
                public Enumerator GetEnumerator() => throw null;
                IEnumerator<T> IEnumerable<T>.GetEnumerator() => throw null;
                IEnumerator IEnumerable.GetEnumerator() => throw null;
                public struct Enumerator : IEnumerator<T>
                {
                    public T Current => throw null;
                    object IEnumerator.Current => throw null;
                    public bool MoveNext() => throw null;
                    public void Reset() => throw null;
                    public void Dispose() => throw null;
                }
            }
        }
        namespace UnityEngine.Networking
        {
            public class UnityWebRequestAsyncOperation : AsyncOperation { }
            public class DownloadHandler : IDisposable
            {
                private DownloadHandler() { }
                public string text => throw null;
                public void Dispose() => throw null;
            }
            public class UnityWebRequest : IDisposable
            {
                public enum Result { InProgress, Success, ConnectionError, ProtocolError, DataProcessingError }
                public static UnityWebRequest Get(string uri) => throw null;
                public static UnityWebRequest Get(Uri uri) => throw null;
                public UnityWebRequestAsyncOperation SendWebRequest() => throw null;
                public Result result => throw null;
                public DownloadHandler downloadHandler => throw null;
                public long responseCode => throw null;
                public void Dispose() => throw null;
            }
        }
        """;
}
