using System;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace Sandspire.Analyzer;

internal static class DeterminismSymbols
{
    internal static string MetadataType(ITypeSymbol type)
    {
        if (type is not INamedTypeSymbol named || named.DeclaringSyntaxReferences.Length != 0) return "";
        return named.OriginalDefinition.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    }

    internal static string Banned(ISymbol symbol)
    {
        var type = symbol as INamedTypeSymbol ?? symbol?.ContainingType;
        var ns = (symbol as INamespaceSymbol ?? type?.ContainingNamespace)?.ToDisplayString();
        if ((ns == "System.Threading" || ns?.StartsWith("System.Threading.", StringComparison.Ordinal) == true)
            && (symbol is INamespaceSymbol || MetadataType(type).Length != 0))
            return "System.Threading";
        for (var current = type; current != null; current = current.ContainingType)
        {
            string name = MetadataType(current);
            if (name is "global::UnityEngine.Random" or "global::UnityEngine.Time" or "global::System.Random"
                or "global::System.Security.Cryptography.RandomNumberGenerator"
                or "global::System.Diagnostics.Stopwatch")
                return name[8..];
        }
        string fullName = MetadataType(type);
        return ForbiddenMember(fullName, symbol?.Name) ? fullName[8..] + "." + symbol.Name : null;
    }

    static bool ForbiddenMember(string type, string name) => type switch
    {
        "global::System.Guid" => name == "NewGuid",
        "global::System.DateTime" => name is "Now" or "UtcNow" or "Today",
        "global::System.DateTimeOffset" => name is "Now" or "UtcNow",
        "global::System.Environment" => name is "TickCount" or "TickCount64",
        "global::System.Linq.ParallelEnumerable" => name == "AsParallel",
        _ => false
    };

    internal static bool HashUse(ISymbol symbol, SyntaxNode node, SemanticModel model)
    {
        if (MetadataType(symbol as ITypeSymbol ?? symbol?.ContainingType) == "global::System.HashCode")
            return true;
        if (symbol is not IMethodSymbol { Name: "GetHashCode" }) return false;
        var invocation = node.FirstAncestorOrSelf<InvocationExpressionSyntax>();
        return invocation == null || model.GetOperation(invocation) is not INameOfOperation;
    }
}
