using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Sandspire.Analyzer;

public sealed class Complexity : CSharpSyntaxWalker
{
    public int Cyclomatic { get; private set; } = 1;
    public int Cognitive { get; private set; }
    int depth;
    public override void Visit(SyntaxNode node)
    {
        if (node == null || node is LocalFunctionStatementSyntax or LambdaExpressionSyntax or
            AnonymousMethodExpressionSyntax) return;
        if (node is IfStatementSyntax conditional) { VisitIf(conditional); return; }
        if (IsBranch(node))
        { Cyclomatic++; Nested(node); return; }
        if (node is SwitchStatementSyntax or SwitchExpressionSyntax) { Nested(node); return; }
        CountDecision(node);
        base.Visit(node);
    }
    void CountDecision(SyntaxNode node)
    {
        if (node is SwitchSectionSyntax section) Cyclomatic += section.Labels.Count;
        if (node is SwitchExpressionArmSyntax) Cyclomatic++;
        if (IsBooleanDecision(node)) { Cyclomatic++; Cognitive++; }
    }
    static bool IsBranch(SyntaxNode node) => node is ForStatementSyntax or ForEachStatementSyntax or
        ForEachVariableStatementSyntax or WhileStatementSyntax or DoStatementSyntax or CatchClauseSyntax or
        ConditionalExpressionSyntax;
    static bool IsBooleanDecision(SyntaxNode node) => node is BinaryPatternSyntax ||
        node.IsKind(SyntaxKind.LogicalAndExpression) || node.IsKind(SyntaxKind.LogicalOrExpression) ||
        node.IsKind(SyntaxKind.CoalesceExpression) || node.IsKind(SyntaxKind.CoalesceAssignmentExpression);
    void Nested(SyntaxNode node)
    {
        Cognitive += 1 + depth; depth++;
        base.Visit(node);
        depth--;
    }
    void VisitIf(IfStatementSyntax node)
    {
        Cyclomatic++; Cognitive += 1 + depth;
        depth++; Visit(node.Condition); Visit(node.Statement); depth--;
        if (node.Else?.Statement is IfStatementSyntax) Visit(node.Else);
        else { depth++; Visit(node.Else); depth--; }
    }
}
