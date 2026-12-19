using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Musoq.Evaluator.Diagnostics;

namespace Musoq.Targets.CSharpClr;

public sealed partial class ExecutionCSharpRenderer
{
    private static IEnumerable<StatementSyntax> RenderStreamingOperator(
        ExecutionPlanOperatorDescriptor descriptor,
        ExecutionNode node,
        StatementSyntax[] statements
    )
    {
        var scope = OperatorProfileCounterFacts.CreateScopeVariableName(descriptor);
        var count = OperatorProfileCounterFacts.CreateOutputRowsVariableName(descriptor);
        yield return OperatorProfileCounterFacts.CreateLongCounterDeclaration(count);
        yield return CreateOperatorScopeDeclaration(descriptor);
        var body = StatementEmitter.CreateBlock([
            .. OperatorProfileCounterFacts.CreateScopeInputRowStatements(descriptor, node),
            .. statements,
        ]);
        yield return SyntaxFactory.TryStatement(
            (BlockSyntax)new CountEmittedRows(count).Visit(body)!,
            default,
            SyntaxFactory.FinallyClause(
                SyntaxFactory.Block(
                    OperatorProfileCounterFacts.CreateScopeRowsStatement(
                        scope,
                        nameof(OperatorProfileScope.AddOutputRows),
                        SyntaxFactory.IdentifierName(count)
                    ),
                    CreateOperatorScopeDisposeStatement(descriptor)
                )
            )
        );
    }

    // Count before suspension. The next MoveNext may never be called.
    private sealed class CountEmittedRows(string count) : CSharpSyntaxRewriter
    {
        public override SyntaxNode VisitLocalFunctionStatement(LocalFunctionStatementSyntax node) => node;

        public override SyntaxNode VisitYieldStatement(YieldStatementSyntax node) =>
            node.IsKind(SyntaxKind.YieldReturnStatement)
                ? SyntaxFactory.Block(SyntaxFactory.ParseStatement($"{count}++;"), node)
                : node;
    }
}
