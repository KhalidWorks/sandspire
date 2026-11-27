using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Sandspire.Analyzer;

public sealed class Complexity : CSharpSyntaxWalker
{
    public int Cyclomatic { get; private set; } = 1;
    public int Cognitive { get; private set; }
    int depth;
    void Branch(SyntaxNode node) { Cyclomatic++; Cognitive += 1 + depth; depth++; foreach (var child in
        node.ChildNodes()) Visit(child); depth--; }
    public override void VisitLocalFunctionStatement(LocalFunctionStatementSyntax node) { }
    public override void VisitSimpleLambdaExpression(SimpleLambdaExpressionSyntax node) { }
    public override void VisitParenthesizedLambdaExpression(ParenthesizedLambdaExpressionSyntax node) { }
    public override void VisitAnonymousMethodExpression(AnonymousMethodExpressionSyntax node) { }
    public override void VisitIfStatement(IfStatementSyntax node)
    {
        Cyclomatic++; Cognitive += 1 + depth;
        depth++; Visit(node.Condition); Visit(node.Statement); depth--;
        Visit(node.Else);
    }
    public override void VisitForStatement(ForStatementSyntax node) => Branch(node);
    public override void VisitForEachStatement(ForEachStatementSyntax node) => Branch(node);
    public override void VisitForEachVariableStatement(ForEachVariableStatementSyntax node) => Branch(node);
    public override void VisitWhileStatement(WhileStatementSyntax node) => Branch(node);
    public override void VisitDoStatement(DoStatementSyntax node) => Branch(node);
    public override void VisitCatchClause(CatchClauseSyntax node) => Branch(node);
    public override void VisitConditionalExpression(ConditionalExpressionSyntax node) => Branch(node);
    public override void VisitSwitchStatement(SwitchStatementSyntax node) { Cognitive += 1 + depth; depth++;
        base.VisitSwitchStatement(node); depth--; }
    public override void VisitSwitchSection(SwitchSectionSyntax node) { Cyclomatic += node.Labels.Count;
        base.VisitSwitchSection(node); }
    public override void VisitSwitchExpression(SwitchExpressionSyntax node) { Cognitive += 1 + depth; depth++;
        base.VisitSwitchExpression(node); depth--; }
    public override void VisitSwitchExpressionArm(SwitchExpressionArmSyntax node) { Cyclomatic++;
        base.VisitSwitchExpressionArm(node); }
    public override void VisitBinaryExpression(BinaryExpressionSyntax node)
    {
        if (node.IsKind(SyntaxKind.LogicalAndExpression) || node.IsKind(SyntaxKind.LogicalOrExpression) ||
            node.IsKind(SyntaxKind.CoalesceExpression)) { Cyclomatic++; Cognitive++; }
        base.VisitBinaryExpression(node);
    }
}
