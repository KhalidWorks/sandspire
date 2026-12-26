using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Sandspire.Analyzer;

internal static class MissingUnity
{
    static readonly Lazy<Dictionary<string, HashSet<string>>> Names = new(() =>
        UnityApiNames.Index.Split('[', StringSplitOptions.RemoveEmptyEntries)
            .ToDictionary(group => group[..group.IndexOf(']')],
                group => group[(group.IndexOf(']') + 1)..]
                    .Split([' ', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal),
                StringComparer.Ordinal));

    static bool Indexed(string owner, string name) => Names.Value.TryGetValue(owner, out var n) && n.Contains(name);

    internal static bool IsDependent(SemanticModel model, Microsoft.CodeAnalysis.Diagnostic diagnostic)
    {
        var node = DiagnosticNode(model, diagnostic);
        if (diagnostic.Id == "CS0161" && node.FirstAncestorOrSelf<MethodDeclarationSyntax>() is { } method)
            return method.Modifiers.Any(SyntaxKind.AsyncKeyword) &&
                MissingType(model, method.ReturnType) == "UnityEngine.Awaitable";
        if (node is not SimpleNameSyntax name) return false;
        return diagnostic.Id switch
        {
            "CS0234" or "CS0246" or "CS0400" => KnownChain(name) || ImportedTypeUse(model, name),
            "CS0103" => KnownChain(name) || IsReceiver(name) && ImportedType(model, name) != null ||
                Unqualified(name) && (MissingBaseMember(model, name) || ImportedStaticMember(model, name)),
            _ => false
        };
    }

    static SyntaxNode DiagnosticNode(SemanticModel model, Microsoft.CodeAnalysis.Diagnostic d) => model.SyntaxTree
        .GetRoot().FindNode(d.Location.SourceSpan, getInnermostNodeForTie: true);

    static string Key(SimpleNameSyntax name, bool attribute = false) =>
        name.Identifier.ValueText + (attribute ? "Attribute" : "") + (name.Arity == 0 ? "" : "`" + name.Arity);

    static bool IsReceiver(SimpleNameSyntax n) => n.Parent is MemberAccessExpressionSyntax m && m.Expression == n;

    static bool Unqualified(SimpleNameSyntax name) => name.Parent switch
    {
        QualifiedNameSyntax qualified => qualified.Left == name,
        AliasQualifiedNameSyntax or MemberBindingExpressionSyntax => false,
        MemberAccessExpressionSyntax member => member.Expression == name,
        _ => true
    };

    static IEnumerable<UsingDirectiveSyntax> Imports(SyntaxNode node) =>
        node.Ancestors().SelectMany(scope => scope switch
        {
            CompilationUnitSyntax file => file.Usings,
            BaseNamespaceDeclarationSyntax ns => ns.Usings,
            _ => default
        });

    static bool ImportedTypeUse(SemanticModel model, SimpleNameSyntax name)
    {
        var type = ImportedType(model, name);
        if (type == null) return false;
        SyntaxNode chain = name;
        while (chain.Parent is QualifiedNameSyntax qualified && qualified.Left == chain)
        {
            type += "." + Key(qualified.Right);
            chain = qualified;
        }
        return KnownType(type) || chain.Parent is AttributeSyntax && KnownType(type + "Attribute");
    }

    static string ImportedType(SemanticModel model, SimpleNameSyntax node)
    {
        if (!Unqualified(node) || model.GetSymbolInfo(node).CandidateSymbols.Length != 0) return null;
        foreach (var import in Imports(node))
        {
            if (import.Alias != null || import.StaticKeyword.IsKind(SyntaxKind.StaticKeyword) ||
                import.Name is not { } name || model.GetSymbolInfo(name).Symbol != null) continue;
            var owner = Qualified(name);
            if (Indexed(owner, Key(node)) ||
                node.FirstAncestorOrSelf<AttributeSyntax>()?.Name == node && Indexed(owner, Key(node, true)))
                return owner + "." + Key(node);
        }
        return null;
    }

    static bool ImportedStaticMember(SemanticModel model, SimpleNameSyntax node) => Imports(node).Any(import =>
        import.StaticKeyword.IsKind(SyntaxKind.StaticKeyword) &&
        import.Name is { } name && model.GetSymbolInfo(name).Symbol == null &&
        Indexed("!" + Qualified(name), node.Identifier.ValueText));

    static string MissingType(SemanticModel model, TypeSyntax type)
    {
        if (model.GetTypeInfo(type).Type is not IErrorTypeSymbol { CandidateSymbols.Length: 0 }) return null;
        if (type is SimpleNameSyntax simple) return ImportedType(model, simple);
        var qualified = Qualified(type);
        return KnownType(qualified) ? qualified : null;
    }

    static bool MissingBaseMember(SemanticModel model, SimpleNameSyntax name)
    {
        var declaration = name.FirstAncestorOrSelf<TypeDeclarationSyntax>();
        if (declaration == null) return false;
        var symbol = model.GetDeclaredSymbol(declaration);
        return symbol?.DeclaringSyntaxReferences.Any(reference =>
            reference.GetSyntax() is TypeDeclarationSyntax part && part.BaseList?.Types.Any(baseType =>
                InheritedOwners(MissingType(model.Compilation.GetSemanticModel(part.SyntaxTree), baseType.Type))
                    .Any(owner => Indexed("@UnityEngine." + owner, name.Identifier.ValueText))) == true) == true;
    }

    static string[] InheritedOwners(string name) => name switch
    {
        "UnityEngine.MonoBehaviour" => ["MonoBehaviour", "Behaviour", "Component", "Object"],
        "UnityEngine.Behaviour" => ["Behaviour", "Component", "Object"],
        "UnityEngine.Component" => ["Component", "Object"],
        "UnityEngine.ScriptableObject" => ["ScriptableObject", "Object"],
        "UnityEngine.Object" => ["Object"],
        _ => []
    };

    static string Qualified(SyntaxNode node) => node switch
    {
        SimpleNameSyntax name => Key(name),
        QualifiedNameSyntax name => Qualified(name.Left) + "." + Key(name.Right),
        AliasQualifiedNameSyntax name when name.Alias.Identifier.Text == "global" => Key(name.Name),
        MemberAccessExpressionSyntax member => Qualified(member.Expression) + "." + Key(member.Name),
        _ => ""
    };

    static bool KnownType(string path)
    {
        int split = path.LastIndexOf('.');
        return split >= 0 && Indexed(path[..split], path[(split + 1)..]);
    }

    static bool KnownNamespace(string path) => path == "UnityEngine" || !KnownType(path) &&
        Names.Value.Keys.Any(owner => owner == path || owner.StartsWith(path + ".", StringComparison.Ordinal));

    static bool KnownChain(SimpleNameSyntax name)
    {
        SyntaxNode chain = name;
        while (chain.Parent is QualifiedNameSyntax or AliasQualifiedNameSyntax) chain = chain.Parent;
        var path = Qualified(chain);
        if (chain.Parent is UsingDirectiveSyntax import)
            return import.Alias != null ? KnownNamespace(path) || KnownType(path) :
                import.StaticKeyword.IsKind(SyntaxKind.StaticKeyword) ? KnownType(path) : KnownNamespace(path);
        if (chain.Parent is not MemberAccessExpressionSyntax)
            return KnownType(path) || chain.Parent is AttributeSyntax && KnownType(path + "Attribute");
        // For an expression, Roslyn can report only the missing root. Stop at the known receiver type.
        while (chain.Parent is MemberAccessExpressionSyntax access && access.Expression == chain)
        {
            chain = access;
            path = Qualified(chain);
            if (KnownType(path) && chain.Parent is MemberAccessExpressionSyntax) return true;
        }
        return false;
    }

    internal static void CheckForbidden(SemanticModel model, Microsoft.CodeAnalysis.Diagnostic diagnostic,
        Action<Location, string> report)
    {
        var node = DiagnosticNode(model, diagnostic);
        SyntaxNode chain = node;
        while (chain.Parent is QualifiedNameSyntax or AliasQualifiedNameSyntax or MemberAccessExpressionSyntax)
            chain = chain.Parent;
        var path = Qualified(chain);
        if (node is SimpleNameSyntax name && ImportedType(model, name) is { } type) path = type;
        if (path == "UnityEngine" && chain.Parent is UsingDirectiveSyntax { Alias.Name.Identifier.ValueText: var a })
            foreach (var use in model.SyntaxTree.GetRoot().DescendantNodes().OfType<MemberAccessExpressionSyntax>())
                if (use.Expression is IdentifierNameSyntax id && id.Identifier.ValueText == a &&
                    model.GetAliasInfo(id) != null && use.Name.Identifier.ValueText is "Random" or "Time")
                    report(use.GetLocation(), "UnityEngine." + use.Name.Identifier.ValueText);
        var parts = path.Split('.');
        if (parts.Length >= 2 && parts[0] == "UnityEngine" && parts[1] is "Time" or "Random")
            report(node.GetLocation(), "UnityEngine." + parts[1]);
    }
}
