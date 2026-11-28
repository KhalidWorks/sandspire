using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Sandspire.Analyzer;

internal static class DeterminismSymbols
{
    internal static string MetadataType(ITypeSymbol type)
    {
        if (type is not INamedTypeSymbol named || named.DeclaringSyntaxReferences.Length != 0) return "";
        return named.OriginalDefinition.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    }

    static readonly HashSet<string> ForbiddenTypes = new(StringComparer.Ordinal)
    {
        "global::UnityEngine.Random", "global::UnityEngine.Time", "global::System.Random",
        "global::System.Security.Cryptography.RandomNumberGenerator", "global::System.Diagnostics.Stopwatch",
        "global::System.Linq.ParallelEnumerable", "global::System.Linq.ParallelQuery",
        "global::System.Linq.ParallelQuery<TSource>"
    };

    static readonly HashSet<string> ForbiddenMembers = new(StringComparer.Ordinal)
    {
        "global::System.Guid.NewGuid",
        "global::System.DateTime.Now", "global::System.DateTime.UtcNow", "global::System.DateTime.Today",
        "global::System.DateTimeOffset.Now", "global::System.DateTimeOffset.UtcNow",
        "global::System.Environment.TickCount", "global::System.Environment.TickCount64"
    };

    internal static string Banned(ISymbol symbol)
    {
        var type = symbol as INamedTypeSymbol ?? symbol?.ContainingType;
        if (UsesThreading(symbol, type)) return "System.Threading";
        for (var current = type; current != null; current = current.ContainingType)
        {
            string name = MetadataType(current);
            if (ForbiddenTypes.Contains(name)) return name[8..];
        }
        string member = MetadataType(type) + "." + symbol?.Name;
        return ForbiddenMembers.Contains(member) ? member[8..] : null;
    }

    static bool UsesThreading(ISymbol symbol, INamedTypeSymbol type)
    {
        if (symbol is not INamespaceSymbol && MetadataType(type).Length == 0) return false;
        var ns = (symbol as INamespaceSymbol ?? type?.ContainingNamespace)?.ToDisplayString();
        return ns == "System.Threading" || ns?.StartsWith("System.Threading.", StringComparison.Ordinal) == true;
    }

    internal static bool HashUse(ISymbol symbol, SyntaxNode node, SemanticModel model)
    {
        if (MetadataType(symbol as ITypeSymbol ?? symbol?.ContainingType) == "global::System.HashCode")
            return true;
        if (symbol is not IMethodSymbol { Name: "GetHashCode" }) return false;
        return node.FirstAncestorOrSelf<InvocationExpressionSyntax>() is not { } invocation
            || model.GetOperation(invocation) is not Microsoft.CodeAnalysis.Operations.INameOfOperation;
    }
}
