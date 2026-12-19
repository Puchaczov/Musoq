using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Musoq.Runtime.Tables;

namespace Musoq.Targets.CSharpClr;

public sealed partial class ExecutionCSharpRenderer
{
    private const string ExecutionStateVariableName = "__musoqExecutionState";

    private IEnumerable<StatementSyntax> CreateExecutionStateDeclarations(
        ExecutionPlan plan,
        ExecutionRenderContext context
    )
    {
        foreach (var state in CreateSubqueryState(plan, context))
            yield return state;
        if (context.Session.IncludeTableResults)
            yield return CreateTableResultsLocalDeclaration(CountExecutionTableSlots(plan.Body));

        if (context.Session.IncludeCteRowResults)
            yield return CreateObjectLocalDeclaration(CteRowResultsFieldName, CreateCteRowResultsTypeSyntax());

        if (context.Session.IncludeCteIndexResults)
            yield return CreateObjectLocalDeclaration(CteIndexResultsFieldName, CreateCteIndexResultsTypeSyntax());

        if (!context.Session.IsSubqueryHelper && _scriptParameterDefinitions.Count > 0)
            yield return CreateExecutionStateLocalDeclaration(context);
    }

    private IEnumerable<StatementSyntax> CreateLikeMatcherStateDeclarations(
        ExecutionPlan plan,
        ExecutionRenderContext context
    ) =>
        plan
            .Body.Nodes.OfType<ExecutionLet>()
            .Where(ExecutionLikeMatcherSyntaxFactory.IsStateDeclaration)
            .Select(declaration => RenderLet(declaration, context));

    private static LocalDeclarationStatementSyntax CreateTableResultsLocalDeclaration(int slotCount)
    {
        ExpressionSyntax initializer =
            slotCount == 0
                ? SyntaxFactory.InvocationExpression(
                    SyntaxFactory.MemberAccessExpression(
                        SyntaxKind.SimpleMemberAccessExpression,
                        SyntaxFactory.IdentifierName(nameof(Array)),
                        SyntaxFactory
                            .GenericName(nameof(Array.Empty))
                            .WithTypeArgumentList(
                                SyntaxFactory.TypeArgumentList(
                                    SyntaxFactory.SingletonSeparatedList<TypeSyntax>(
                                        CreateTypeSyntax(typeof(List<Row>))
                                    )
                                )
                            )
                    )
                )
                : SyntaxFactory.ArrayCreationExpression(
                    SyntaxFactory
                        .ArrayType(CreateTypeSyntax(typeof(List<Row>)))
                        .WithRankSpecifiers(
                            SyntaxFactory.SingletonList(
                                SyntaxFactory.ArrayRankSpecifier(
                                    SyntaxFactory.SingletonSeparatedList<ExpressionSyntax>(
                                        SyntaxFactory.LiteralExpression(
                                            SyntaxKind.NumericLiteralExpression,
                                            SyntaxFactory.Literal(slotCount)
                                        )
                                    )
                                )
                            )
                        )
                );

        return CreateLocalDeclaration(SyntaxFactory.IdentifierName("var"), "_tableResults", initializer);
    }

    private static LocalDeclarationStatementSyntax CreateObjectLocalDeclaration(string variableName, TypeSyntax type)
    {
        return CreateLocalDeclaration(
            SyntaxFactory.IdentifierName("var"),
            variableName,
            SyntaxFactory.ObjectCreationExpression(type).WithArgumentList(SyntaxFactory.ArgumentList())
        );
    }

    private LocalDeclarationStatementSyntax CreateExecutionStateLocalDeclaration(ExecutionRenderContext context)
    {
        return CreateLocalDeclaration(
            SyntaxFactory.IdentifierName("var"),
            ExecutionStateVariableName,
            SyntaxFactory
                .InvocationExpression(
                    SyntaxFactory.MemberAccessExpression(
                        SyntaxKind.SimpleMemberAccessExpression,
                        SyntaxFactory.IdentifierName(nameof(ExecutionState)),
                        SyntaxFactory.IdentifierName(nameof(ExecutionState.Capture))
                    )
                )
                .WithArgumentList(
                    CreateArgumentList(
                        context.Session.UseQueryRunContext
                            ? SyntaxFactory.ParseExpression("queryContext.TypedParameters")
                            : SyntaxFactory.IdentifierName(nameof(ITypedParameterizedRunnable.TypedParameters))
                    )
                )
        );
    }

    private static int CountExecutionTableSlots(ExecutionBlock block)
    {
        var maxIndex = FlattenNodes(block)
            .OfType<ExecutionStoreTable>()
            .Select(static store => store.TableIndex)
            .DefaultIfEmpty(-1)
            .Max();

        return maxIndex + 1;
    }
}
