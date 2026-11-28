using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace Sandspire.Analyzer;

internal sealed class UnorderedEnumeration
{
    readonly ILookup<ISymbol, IOperation> _values;

    internal UnorderedEnumeration(IEnumerable<SemanticModel> models)
    {
        _values = models.SelectMany(Writes).Where(w => w.Symbol != null)
            .ToLookup(w => w.Symbol, w => w.Value, SymbolEqualityComparer.Default);
    }

    static IEnumerable<(ISymbol Symbol, IOperation Value)> Writes(SemanticModel model) =>
        model.SyntaxTree.GetRoot().DescendantNodes()
            .Where(node => node is AssignmentExpressionSyntax or EqualsValueClauseSyntax or DeclarationPatternSyntax
                or VarPatternSyntax or RecursivePatternSyntax)
            .SelectMany(node => Writes(model.GetOperation(node)));

    static IEnumerable<(ISymbol Symbol, IOperation Value)> Writes(IOperation operation) => operation switch
    {
        IVariableInitializerOperation { Parent: IVariableDeclaratorOperation declaration } init =>
            new[] { (Symbol: (ISymbol)declaration.Symbol, init.Value) },
        IFieldInitializerOperation init => init.InitializedFields.Select(field => ((ISymbol)field, init.Value)),
        IAssignmentOperation write => AssignmentWrites(write.Target, write.Value),
        IDeclarationPatternOperation pattern => new[] { (pattern.DeclaredSymbol, MatchedValue(pattern)) },
        IRecursivePatternOperation pattern => new[] { (pattern.DeclaredSymbol, MatchedValue(pattern)) },
        _ => []
    };

    static IOperation MatchedValue(IPatternOperation pattern)
    {
        var parent = pattern.Parent;
        while (parent is IBinaryPatternOperation or INegatedPatternOperation) parent = parent.Parent;
        return parent switch
        {
            IIsPatternOperation test => test.Value,
            IPatternCaseClauseOperation { Parent.Parent: ISwitchOperation statement } => statement.Value,
            ISwitchExpressionArmOperation { Parent: ISwitchExpressionOperation expression } => expression.Value,
            _ => null
        };
    }

    static IEnumerable<(ISymbol Symbol, IOperation Value)> AssignmentWrites(IOperation target, IOperation value)
    {
        if (target is IDeclarationExpressionOperation declaration)
            return AssignmentWrites(declaration.Expression, value);
        if (target is ITupleOperation targets && value is ITupleOperation values)
            return targets.Elements.Zip(values.Elements).SelectMany(pair => AssignmentWrites(pair.First, pair.Second));
        return new[] { (ReferencedStorage(target), value) };
    }

    static ISymbol ReferencedStorage(IOperation operation) => operation switch
    {
        ILocalReferenceOperation local => local.Local,
        IFieldReferenceOperation field => field.Field,
        _ => null
    };

    internal bool Enumerates(IOperation operation) => operation switch
    {
        IForEachLoopOperation loop => Unordered(loop.Collection),
        IInvocationOperation invocation => EnumeratesInvocation(invocation),
        ITranslatedQueryOperation query => query.Operation.DescendantsAndSelf().OfType<IInvocationOperation>()
            .Any(EnumeratesInvocation),
        _ => false
    };

    bool EnumeratesInvocation(IInvocationOperation invocation)
    {
        var method = invocation.TargetMethod.ReducedFrom ?? invocation.TargetMethod;
        string type = DeterminismSymbols.MetadataType(method.ContainingType);
        if (type is "global::System.Linq.Enumerable" or "global::System.Linq.Queryable"
            or "global::System.Linq.ParallelEnumerable")
            return Unordered(invocation.Instance) || invocation.Arguments.Any(a => EnumeratesArgument(method, a));
        if (method.Name != "GetEnumerator") return false;
        return Unordered(invocation.Instance ?? invocation.Arguments.FirstOrDefault()?.Value);
    }

    bool EnumeratesArgument(IMethodSymbol method, IArgumentOperation argument)
    {
        if (argument.Parameter?.OriginalDefinition is not { } parameter) return false;
        if (method.Name == "SelectMany" && parameter.Name == method.Parameters[1].Name)
            return UnorderedSelector(argument.Value);
        return DeterminismSymbols.MetadataType(parameter.Type) is
            ("global::System.Collections.IEnumerable" or "global::System.Collections.Generic.IEnumerable<T>"
            or "global::System.Linq.IQueryable<T>" or "global::System.Linq.ParallelQuery<TSource>")
            && Unordered(argument.Value);
    }

    bool UnorderedSelector(IOperation selector) => selector switch
    {
        IConversionOperation conversion => UnorderedSelector(conversion.Operand),
        IDelegateCreationOperation creation => UnorderedSelector(creation.Target),
        IAnonymousFunctionOperation lambda => UnorderedReturn(lambda.Body),
        _ => false
    };

    bool UnorderedReturn(IOperation operation) => operation switch
    {
        IAnonymousFunctionOperation or ILocalFunctionOperation => false,
        IReturnOperation result => Unordered(result.ReturnedValue),
        _ => operation.ChildOperations.Any(UnorderedReturn)
    };

    bool Unordered(IOperation value) => Origin(value, new HashSet<ISymbol>(SymbolEqualityComparer.Default));

    bool Origin(IOperation value, HashSet<ISymbol> active)
    {
        if (value == null) return false;
        if (IsUnorderedType(value.Type)) return true;
        var symbol = ReferencedStorage(value);
        return symbol != null ? AssignedOrigin(symbol, active) : ExpressionOrigin(value, active);
    }

    bool ExpressionOrigin(IOperation value, HashSet<ISymbol> active) => value switch
    {
        IConversionOperation conversion => Origin(conversion.Operand, active),
        IConditionalAccessInstanceOperation receiver => Origin(ConditionalReceiver(receiver), active),
        IPropertyReferenceOperation { Property.Name: "Keys" or "Values" } property =>
            Origin(property.Instance, active),
        _ => BranchOrigin(value, active)
    };

    bool BranchOrigin(IOperation value, HashSet<ISymbol> active) => value switch
    {
        IConditionalOperation branch => Origin(branch.WhenTrue, active) || Origin(branch.WhenFalse, active),
        IConditionalAccessOperation access => Origin(access.WhenNotNull, active),
        ICoalesceOperation coalesce => Origin(coalesce.Value, active) || Origin(coalesce.WhenNull, active),
        ISwitchExpressionOperation choice => choice.Arms.Any(arm => Origin(arm.Value, active)),
        _ => false
    };

    static IOperation ConditionalReceiver(IOperation receiver)
    {
        for (var child = receiver; child.Parent != null; child = child.Parent)
            if (child.Parent is IConditionalAccessOperation access && ReferenceEquals(access.WhenNotNull, child))
                return access.Operation;
        return null;
    }

    bool AssignedOrigin(ISymbol symbol, HashSet<ISymbol> active)
    {
        if (!active.Add(symbol)) return false;
        bool unordered = _values[symbol].Any(value => Origin(value, active));
        active.Remove(symbol);
        return unordered;
    }

    static bool IsUnorderedType(ITypeSymbol type)
    {
        for (var current = type as INamedTypeSymbol; current != null; current = current.BaseType)
        {
            string name = DeterminismSymbols.MetadataType(current);
            if (name is "global::System.Collections.Generic.Dictionary<TKey, TValue>"
                or "global::System.Collections.Generic.HashSet<T>"
                or "global::System.Collections.Generic.Dictionary<TKey, TValue>.KeyCollection"
                or "global::System.Collections.Generic.Dictionary<TKey, TValue>.ValueCollection")
                return true;
        }
        return false;
    }
}
