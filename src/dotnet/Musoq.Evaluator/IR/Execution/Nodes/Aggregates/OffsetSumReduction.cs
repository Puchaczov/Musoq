using System.Collections.Generic;
using Musoq.Evaluator.IR.Analysis;
using Musoq.Evaluator.IR.Expressions;

namespace Musoq.Evaluator.IR.Execution;

internal sealed record OffsetSumReduction(
    ExecutionEnsureAggregateGroup Group,
    ExecutionFieldRead Input,
    IReadOnlyList<OffsetSumReduction.Term> Terms
)
{
    internal sealed record Term(ExecutionAggregateSet Update, long Offset);

    // Narrow updates stay inexpensive in the generated loop. Reserve the shared
    // accumulator and its final projection for wide, homogeneous aggregates.
    internal const int MinimumTerms = 24;

    // Rebind after scalar extraction. Only the single field and the exact
    // additions feeding the sums may disappear from the original loop.
    internal static OffsetSumReduction? Match(ExecutionForEach loop)
    {
        if (
            loop.Source is not ExecutionRowStream { Kind: ExecutionRowStreamKind.Chunks }
            || loop.Body.Nodes
                is not [
                    ExecutionEnsureAggregateGroup
                    {
                        GroupShape:
                        {
                            Keys.Count: 0,
                            CapturedFields.Count: 0,
                            OwnerFields.Count: 0,
                            Accumulators.Count: >= MinimumTerms
                        }
                    } group,
                    ..,
                ]
        )
            return null;

        var locals = new Dictionary<ExecutionVariable, ExecutionExpression>();
        var used = new HashSet<ExecutionVariable>();
        var terms = new List<Term>();
        ExecutionFieldRead? input = null;
        for (var i = 1; i < loop.Body.Nodes.Count; i++)
        {
            var node = loop.Body.Nodes[i];
            if (node is ExecutionLet let)
            {
                if (
                    let.Value is not (ExecutionFieldRead or ExecutionBinary { Kind: BinaryOpKind.Add })
                    || !ExpressionStabilityAnalyzer.IsStable(let.Value)
                    || !locals.TryAdd(let.Variable, let.Value)
                )
                    return null;
                continue;
            }

            if (
                node
                    is not ExecutionAggregateSet
                    {
                        FilterPredicate: null,
                        AccumulatorInput: { } argument,
                        Arguments: [_, var value],
                        Accumulator: { ParentDepth: 0, OwnerFieldName: null, Kernel: var kernel }
                    } update
                || update.Group != group.CurrentGroup
                || value != argument
                || AggregateInlinePolicy.Resolve(kernel) != AggregateInlineKind.Sum
                || kernel.UnderlyingResultType != typeof(long)
                || Resolve(argument)
                    is not ExecutionBinary
                    {
                        Kind: BinaryOpKind.Add,
                        Right: ExecutionLiteral { Value: { Kind: ExecutionConstantKind.SignedInteger } literal }
                    } add
                || Resolve(add.Left)
                    is not ExecutionFieldRead
                    {
                        AccessStrategy: ClrPropertyAccess or GeneratedFieldAccess,
                        EnumType: null
                    } field
                || field.Alias != loop.Item.Name
                || !ExpressionStabilityAnalyzer.IsStable(field)
                || !IsLong(field.ReturnType)
                || !IsLong(add.ReturnType)
                || input != null && input != field
            )
                return null;
            input = field;
            terms.Add(new Term(update, literal.SignedInteger));
        }

        return input is not null && terms.Count == group.GroupShape.Accumulators.Count && used.Count == locals.Count
            ? new(group, input, ExecutionIrCollections.Freeze(terms))
            : null;

        ExecutionExpression? Resolve(ExecutionExpression expression)
        {
            if (expression is not ExecutionVariableRead local)
                return expression;
            used.Add(local.Variable);
            return locals.GetValueOrDefault(local.Variable);
        }

        static bool IsLong(ExecutionTypeRef type) =>
            type.ResolveClrType() == typeof(long) || type.ResolveClrType() == typeof(long?);
    }
}
