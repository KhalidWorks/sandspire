using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using static Sandspire.Analyzer.MissingUnity;

namespace Sandspire.Analyzer;

internal static class UnityApiNames
{
    internal static bool HasUncertainBinding(SemanticModel model, SyntaxNode node)
    {
        if (node is IdentifierNameSyntax { IsVar: true } &&
            (node.Parent is VariableDeclarationSyntax declaration && declaration.Type == node ||
             node.Parent is RefTypeSyntax { Parent: VariableDeclarationSyntax })) return false;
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
            PatternSyntax pattern when KnownColliderPattern(model, pattern) => false,
            CastExpressionSyntax cast when KnownColliderCast(model, cast) => false,
            ConstantPatternSyntax => !FromSurface(model.GetSymbolInfo(expression).Symbol) ||
                type.TypeKind != TypeKind.Enum,
            TupleTypeSyntax or TupleElementSyntax or ArrayTypeSyntax or
                FieldDeclarationSyntax or PropertyDeclarationSyntax => false,
            BaseTypeSyntax => type.Name is not ("MonoBehaviour" or "ScriptableObject") || !FromSurface(type),
            TypeArgumentListSyntax args => !GameplayValue(type) &&
                !KnownTypeArgument(model.GetSymbolInfo(args.Parent).Symbol),
            ForEachStatementSyntax loop => !KnownEnumeration(model, loop),
            _ => true
        };
    }

    static bool KnownColliderPattern(SemanticModel model, PatternSyntax pattern) =>
        model.GetOperation(pattern) is IPatternOperation operation &&
        IsCollider(operation.InputType) && IsCollider(operation.NarrowedType) &&
        operation is ITypePatternOperation or IDeclarationPatternOperation;

    static bool KnownColliderCast(SemanticModel model, CastExpressionSyntax cast) =>
        IsCollider(model.GetTypeInfo(cast.Expression).Type) && IsCollider(model.GetTypeInfo(cast.Type).Type);

    static bool IsCollider(ITypeSymbol type) => FromSurface(type) && type.Name is
        "Collider" or "BoxCollider" or "SphereCollider" or "CapsuleCollider" or "MeshCollider";

    static bool IsNamePosition(SyntaxNode context) => context is
        QualifiedNameSyntax or AliasQualifiedNameSyntax or UsingDirectiveSyntax or AttributeSyntax or
        VariableDeclarationSyntax or ParameterSyntax or MethodDeclarationSyntax or
        TypeOfExpressionSyntax or ObjectCreationExpressionSyntax;

    static bool KnownTypeArgument(ISymbol symbol) => FromSurface(symbol) &&
        symbol is IMethodSymbol
            { ContainingType.Name: "GameObject", Name: "AddComponent" or "GetComponentsInChildren" };

    static bool UncertainValueUse(SemanticModel model, ExpressionSyntax expression)
    {
        var types = model.GetTypeInfo(expression);
        if (!DependsOnUnity(types.Type) && !DependsOnUnity(types.ConvertedType)) return false;
        if (GameplayUse(model, expression)) return false;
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
             SurfaceImports(model, name).Any(i => i is INamedTypeSymbol) && !KnownImport(symbol as INamedTypeSymbol));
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

    static IEnumerable<ISymbol> SurfaceImports(SemanticModel model, SyntaxNode node) =>
        model.GetImportScopes(node.SpanStart).SelectMany(scope => scope.Imports)
            .Select(import => import.NamespaceOrType).Where(ContainsSurface);
    static bool UncertainOverload(SemanticModel model, InvocationExpressionSyntax call)
    {
        var method = model.GetSymbolInfo(call).Symbol as IMethodSymbol;
        if (method?.ReducedFrom != null && !FromSurface(method.ReducedFrom) &&
            SurfaceImports(model, call).Any()) return true;
        if (call.Expression is SimpleNameSyntax && FromSurface(method) &&
            SurfaceImports(model, call).OfType<INamedTypeSymbol>().Any(type =>
                !SymbolEqualityComparer.Default.Equals(type, method.ContainingType))) return true;
        if (model.GetOperation(call) is IInvocationOperation invocation &&
            invocation.Arguments.All(argument => argument.InConversion.IsIdentity)) return false;
        var candidates = model.GetMemberGroup(call.Expression).OfType<IMethodSymbol>().ToArray();
        return candidates.Length > 1 && candidates.Any(candidate =>
            !FromSurface(candidate) && candidate.Parameters.Any(parameter => DependsOnUnity(parameter.Type)));
    }

    static bool UncertainMethodGroup(SemanticModel model, ExpressionSyntax expression) =>
        expression is SimpleNameSyntax or MemberAccessExpressionSyntax &&
        expression.Parent is not (InvocationExpressionSyntax or MemberAccessExpressionSyntax) &&
        model.GetSymbolInfo(expression).Symbol is IMethodSymbol { MethodKind: MethodKind.Ordinary } method &&
        !IsProbeEventHandler(model, expression) && (FromSurface(method) || DependsOnUnity(method.ReturnType) ||
         method.Parameters.Any(parameter => DependsOnUnity(parameter.Type)));

    static bool IsProbeEventHandler(SemanticModel model, ExpressionSyntax expression) =>
        expression.Parent is AssignmentExpressionSyntax assignment &&
        model.GetSymbolInfo(assignment.Left).Symbol is IEventSymbol evt && FromSurface(evt) &&
        assignment.Kind() is SyntaxKind.AddAssignmentExpression or SyntaxKind.SubtractAssignmentExpression;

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

    // Let Roslyn check value flow with the authored signatures. Unknown member names,
    // missing project types, bad conversions and compiler ambiguities stay errors.
    static bool GameplayUse(SemanticModel model, ExpressionSyntax expression)
    {
        var types = model.GetTypeInfo(expression);
        return GameplayValue(types.Type) || GameplayValue(types.ConvertedType) ||
            expression.Parent is SwitchExpressionSyntax && FromSurface(types.Type) &&
            types.Type.TypeKind == TypeKind.Enum;
    }

    internal static bool GameplayValue(ITypeSymbol type)
    {
        if (type is IArrayTypeSymbol array) return GameplayValue(array.ElementType);
        if (type is not INamedTypeSymbol named) return false;
        if (IsCollider(named)) return true;
        if (FromSurface(named) && named.Name is "Vector2" or "Vector3" or "Rect" or "Mesh" or "Transform" or
            "Pose" or "Bounds" or "LayerMask" or "Quaternion" or "RaycastHit" or "PhysicsScene" or "Scene" or
            "QueryTriggerInteraction") return true;
        return !named.IsUnboundGenericType && named.TypeArguments.Any(t =>
            !SymbolEqualityComparer.Default.Equals(named, t) && GameplayValue(t));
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
            => KnownEnumeration(model, loop),
        AssignmentExpressionSyntax assignment => IsDiscard(model, assignment) ||
            IsProbeEventHandler(model, expression),
        _ => false
    };
    static bool KnownEnumeration(SemanticModel model, ForEachStatementSyntax loop) =>
        model.GetForEachStatementInfo(loop) is { ElementConversion.IsIdentity: true } info &&
        (FromSurface(info.GetEnumeratorMethod) || model.GetTypeInfo(loop.Expression).Type is IArrayTypeSymbol);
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
        model.GetSymbolInfo(call).Symbol is IMethodSymbol method && FromSurface(method) &&
        (method.Name is "DontDestroyOnLoad" or "Destroy" or "FromAsyncOperation" ||
         method is { Name: "MoveGameObjectToScene", ContainingType.Name: "SceneManager" });
}
