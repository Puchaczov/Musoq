using System.Collections.Generic;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Musoq.Targets.CSharpClr;

public sealed partial class ExecutionCSharpRenderer
{
    internal static IEnumerable<StatementSyntax> CreateOpeningPhaseStatements(
        ExecutionBlock block,
        string queryIdentifier
    )
    {
        if (ContainsInjectQueryStatsMethodCall(block))
            yield return CreateStatsDeclaration();
    }

    private static LocalDeclarationStatementSyntax CreateStatsDeclaration()
    {
        return CreateLocalDeclaration(
            SyntaxFactory.IdentifierName("var"),
            StatsVariableName,
            SyntaxFactory
                .ObjectCreationExpression(CreateTypeSyntax(typeof(AmendableQueryStats)))
                .WithArgumentList(SyntaxFactory.ArgumentList())
        );
    }

    // Helpers share the root's progress context. They close only their own phase.
    private static StatementSyntax CreateClosingPhaseStatement(
        string queryIdentifier,
        ExecutionRenderSession session
    ) =>
        session.IsSubqueryHelper
            ? QueryEmitter.GeneratePhaseChangeStatement(queryIdentifier, QueryPhase.End)
            : QueryEmitter.GenerateCompletionAndEndStatement(queryIdentifier);
}
