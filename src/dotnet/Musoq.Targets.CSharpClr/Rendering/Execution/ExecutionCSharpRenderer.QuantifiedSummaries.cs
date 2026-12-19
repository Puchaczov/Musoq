using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Musoq.Targets.CSharpClr;

public sealed partial class ExecutionCSharpRenderer
{
    private StatementSyntax CreateQuantifiedSummary(
        ExecutionSubquery query,
        ExecutionQuantifiedSummary summary,
        ExecutionRenderContext context
    )
    {
        var type = SummaryType(summary);
        var build = SyntaxFactory
            .InvocationExpression(SyntaxFactory.ParseExpression($"{type}.Create"))
            .WithArgumentList(
                CreateArgumentList(
                    RenderSubqueryRows(query, context),
                    BooleanValue(summary.Membership),
                    SyntaxFactory.IdentifierName("token")
                )
            );
        return DeclareLazySubquery(type, SummaryName(summary), build);
    }

    private ExpressionSyntax RenderSummaryComparison(
        ExecutionSubquery query,
        ExecutionQuantifiedSummary summary,
        ExecutionRenderContext context
    ) =>
        SyntaxFactory
            .InvocationExpression(SyntaxFactory.ParseExpression($"{SummaryType(summary)}.Evaluate"))
            .WithArgumentList(
                CreateArgumentList(
                    RenderExpression(query.Operand!, context),
                    SyntaxFactory.IdentifierName(SummaryName(summary)),
                    SyntaxFactory.ParseExpression($"global::Musoq.Runtime.QuantifiedComparison.{summary.Comparison}"),
                    BooleanValue(summary.All),
                    SyntaxFactory.IdentifierName("token")
                )
            );

    private static string SummaryType(ExecutionQuantifiedSummary summary) =>
        $"global::Musoq.Runtime.QuantifiedSummary<{CreateTypeSyntax(summary.ValueType)}>";

    private static string SummaryName(ExecutionQuantifiedSummary summary) => $"__summary{summary.Identifier}";

    private static LiteralExpressionSyntax BooleanValue(bool value) =>
        SyntaxFactory.LiteralExpression(value ? SyntaxKind.TrueLiteralExpression : SyntaxKind.FalseLiteralExpression);
}
