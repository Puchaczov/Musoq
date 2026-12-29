using System.Collections.Generic;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Musoq.Targets.CSharpClr;

public sealed partial class ExecutionCSharpRenderer
{
    private BlockSyntax RenderSharedNumericUpdates(SharedNumericUpdates shared, ExecutionRenderContext context)
    {
        var first = shared.Numeric;
        return RenderInlineNullableValueSet(
            first,
            CreateAggregateAccumulatorAccess(first.Group, first.Accumulator),
            CastIfNeeded(RenderExpression(shared.Input, context), first.Accumulator.Kernel.ResultType),
            (current, state) =>
                shared.ShareExtremaInitialization
                    ? SharedExtremaBody(shared, current, state)
                    : SharedNumericBody(shared, current)
        );
    }

    private static List<StatementSyntax> SharedExtremaBody(
        SharedNumericUpdates shared,
        IdentifierNameSyntax current,
        ExpressionSyntax initializationState
    )
    {
        var statements = new List<StatementSyntax>();
        var initial = new List<StatementSyntax>();
        var next = new List<StatementSyntax>();
        foreach (var set in shared.Sets)
        {
            var state = CreateAggregateAccumulatorAccess(set.Group, set.Accumulator);
            var kind = AggregateInlinePolicy.Resolve(set.Accumulator.Kernel);
            if (kind == AggregateInlineKind.CountNullable)
            {
                statements.Add(CreateCountIncrementStatement(state));
                continue;
            }

            var value = CreateStateFieldAccess(state, "Value");
            var assign = SyntaxFactory.ExpressionStatement(
                SyntaxFactory.AssignmentExpression(SyntaxKind.SimpleAssignmentExpression, value, current)
            );
            initial.Add(assign);
            initial.Add(CreateHasValueAssignment(state));
            var comparison =
                kind == AggregateInlineKind.Min ? SyntaxKind.LessThanExpression : SyntaxKind.GreaterThanExpression;
            next.Add(
                SyntaxFactory.IfStatement(
                    SyntaxFactory.BinaryExpression(comparison, current, value),
                    StatementEmitter.CreateBlock(assign)
                )
            );
        }

        statements.Add(
            SyntaxFactory.IfStatement(
                CreateStateFieldAccess(initializationState, "HasValue"),
                SyntaxFactory.Block(next),
                SyntaxFactory.ElseClause(SyntaxFactory.Block(initial))
            )
        );
        return statements;
    }

    private static List<StatementSyntax> SharedNumericBody(SharedNumericUpdates shared, IdentifierNameSyntax current)
    {
        var statements = new List<StatementSyntax>();
        if (shared.Total is { RequiresDecimalMergeProof: true })
            statements.Add(SyntaxFactory.ParseStatement($"if (!__bounds.TryInclude({current})) return false;"));

        foreach (var set in shared.Sets)
        {
            var state = CreateAggregateAccumulatorAccess(set.Group, set.Accumulator);
            var kind = AggregateInlinePolicy.Resolve(set.Accumulator.Kernel);
            if (
                kind is AggregateInlineKind.Avg or AggregateInlineKind.Sum
                && shared.Total is { } total
                && !ReferenceEquals(set, total)
            )
            {
                // Both totals start empty, consume the same contributions and merge in the same order.
                var source = CreateAggregateAccumulatorAccess(total.Group, total.Accumulator);
                var value = CreateStateFieldAccess(source, TotalField(total));
                statements.Add(
                    SyntaxFactory.ExpressionStatement(
                        SyntaxFactory.AssignmentExpression(
                            SyntaxKind.SimpleAssignmentExpression,
                            CreateStateFieldAccess(state, TotalField(set)),
                            value
                        )
                    )
                );
                if (kind == AggregateInlineKind.Avg)
                    statements.Add(CreateCountIncrementStatement(state));
                statements.Add(CreateHasValueAssignment(state));
                continue;
            }

            statements.AddRange(
                kind switch
                {
                    AggregateInlineKind.CountNullable => [CreateCountIncrementStatement(state)],
                    AggregateInlineKind.Sum => CreateInlineSumStatements(current, state),
                    AggregateInlineKind.Avg => CreateInlineAvgStatements(current, state),
                    AggregateInlineKind.Min => CreateInlineExtremumStatements(
                        current,
                        state,
                        SyntaxKind.LessThanExpression
                    ),
                    AggregateInlineKind.Max => CreateInlineExtremumStatements(
                        current,
                        state,
                        SyntaxKind.GreaterThanExpression
                    ),
                    _ => throw new InvalidOperationException("Unsupported shared numeric update."),
                }
            );
        }
        return statements;
    }

    private static string TotalField(ExecutionAggregateSet set) =>
        AggregateInlinePolicy.Resolve(set.Accumulator.Kernel) == AggregateInlineKind.Avg ? "Sum" : "Value";
}
