using System.Linq;
using Musoq.Evaluator.Helpers;
using Musoq.Evaluator.IR.Bindings;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.Nodes;
using Musoq.Schema;

namespace Musoq.Evaluator.IR.Planning;

// Let the final stable sort consume matched scalar values directly. A projection
// with hidden sort keys still needs its boundary. Only inline interval
// operations over stable scalar columns of validated inner matches.
internal static class OrderedJoinProjection
{
    internal static PhysicalNode Plan(PhysicalNode root)
    {
        if (
            root
                is not PhysicalMultiStatementNode
                {
                    Statements: [
                        PhysicalProjectNode { IsDistinct: false, Input: { } join } producer,
                        PhysicalSortNode
                        {
                            Input: PhysicalProjectNode
                            {
                                IsDistinct: false,
                                Input: PhysicalCteRefNode { IntermediateProducerId: { } id } reference
                            } final
                        } sort,
                    ],
                    IntermediateProducers: [{ StatementIndex: 0 } binding]
                }
            || join
                is not (
                    PhysicalHashJoinNode
                    {
                        Kind: JoinKind.Inner,
                        Left: PhysicalSchemaScanNode,
                        Right: PhysicalSchemaScanNode,
                        GroupMaximum: null
                    }
                    or PhysicalSortMergeJoinNode
                    {
                        Kind: JoinKind.Inner,
                        Left: PhysicalSchemaScanNode,
                        Right: PhysicalSchemaScanNode,
                        SecondaryRange: not null
                    }
                )
            || id != binding.Source.ProducerId
            || producer.Fields.Any(field => field.Expression is not ColumnRef { Stability: ColumnStability.Stable })
        )
            return root;

        var fields = new ProjectedField[final.Fields.Length];
        var intervals = join is PhysicalSortMergeJoinNode { ValidateIntervals: true };
        if (!intervals && producer.Fields.Length != fields.Length)
            return root;
        var used = new bool[producer.Fields.Length];
        for (var index = 0; index < fields.Length; index++)
        {
            var field = final.Fields[index];
            if (
                intervals
                && field.Expression is MethodCall call
                && call.Method.DeclaringType == typeof(IntervalOperations)
            )
            {
                var args = new IrExpression[call.Arguments.Count];
                for (int arg = 0; arg < args.Length; arg++)
                {
                    if (call.Arguments[arg] is not ColumnRef input || Resolve(input) is not { } position)
                        return root;
                    args[arg] = producer.Fields[position].Expression;
                }
                fields[index] = field with { Expression = call with { Arguments = args } };
                continue;
            }
            if (field.Expression is not ColumnRef target || Resolve(target) is not { } source || used[source])
                return root;
            used[source] = true;
            fields[index] = field with { Expression = producer.Fields[source].Expression };
        }

        var keys = new OrderField[sort.Keys.Length];
        for (var index = 0; index < keys.Length; index++)
        {
            var key = sort.Keys[index];
            if (key.Expression is not ColumnRef column || Resolve(column) is not { } source || !used[source])
                return root;
            keys[index] = key with { Expression = producer.Fields[source].Expression };
        }
        return new PhysicalSortNode(keys, new PhysicalProjectNode(fields, join));

        int? Resolve(ColumnRef column)
        {
            var name =
                column.Alias == reference.Alias || string.IsNullOrEmpty(column.Alias)
                    ? column.ColumnName
                    : $"{column.Alias}.{column.ColumnName}";
            int? found = null;
            for (var i = 0; i < producer.Fields.Length; i++)
            {
                var field = producer.Fields[i];
                if (field.OutputName != name)
                    continue;
                if (found.HasValue || field.Expression.ReturnType != column.ReturnType)
                    return null;
                found = i;
            }
            return found;
        }
    }
}
