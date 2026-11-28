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

    static IEnumerable<(ISymbol Symbol, IOperation Value)> Writes(SemanticModel model)
    {
        foreach (var node in model.SyntaxTree.GetRoot().DescendantNodes())
        {
            if (node is AssignmentExpressionSyntax or EqualsValueClauseSyntax)
                yield return Write(model.GetOperation(node));
        }
    }

    static (ISymbol Symbol, IOperation Value) Write(IOperation operation) => operation switch
    {
        IVariableInitializerOperation { Parent: IVariableDeclaratorOperation declaration } init =>
            (declaration.Symbol, init.Value),
        IFieldInitializerOperation init => (init.InitializedFields.SingleOrDefault(), init.Value),
        ISimpleAssignmentOperation { Target: ILocalReferenceOperation local } write => (local.Local, write.Value),
        ISimpleAssignmentOperation { Target: IFieldReferenceOperation field } write => (field.Field, write.Value),
        _ => default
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
            return Unordered(invocation.Instance) || invocation.Arguments.Any(a => Unordered(a.Value));
        if (method.Name != "GetEnumerator") return false;
        return Unordered(invocation.Instance ?? invocation.Arguments.FirstOrDefault()?.Value);
    }

    bool Unordered(IOperation value) => Origin(value, new HashSet<ISymbol>(SymbolEqualityComparer.Default));

    bool Origin(IOperation value, HashSet<ISymbol> active)
    {
        if (value == null) return false;
        if (IsUnorderedType(value.Type)) return true;
        return value switch
        {
            IConversionOperation conversion => Origin(conversion.Operand, active),
            ILocalReferenceOperation local => AssignedOrigin(local.Local, active),
            IFieldReferenceOperation field => AssignedOrigin(field.Field, active),
            IConditionalOperation branch => Origin(branch.WhenTrue, active) || Origin(branch.WhenFalse, active),
            IConditionalAccessOperation access => Origin(access.WhenNotNull, active),
            IConditionalAccessInstanceOperation receiver => Origin(ConditionalReceiver(receiver), active),
            ICoalesceOperation coalesce => Origin(coalesce.Value, active) || Origin(coalesce.WhenNull, active),
            IPropertyReferenceOperation property when property.Property.Name is "Keys" or "Values" =>
                Origin(property.Instance, active),
            _ => false
        };
    }

    static IOperation ConditionalReceiver(IOperation receiver)
    {
        for (var parent = receiver.Parent; parent != null; parent = parent.Parent)
            if (parent is IConditionalAccessOperation access) return access.Operation;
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
