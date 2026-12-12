using System.Linq;
using Musoq.Evaluator.IR.Bindings;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.Nodes;
using Musoq.Schema;

namespace Musoq.Evaluator.IR.Planning;

// Let the final stable sort consume matched scalar values directly. A projection
// that evaluates expressions or drops hidden sort keys still needs its boundary.
internal static class OrderedJoinProjection
{
    internal static PhysicalNode Plan(PhysicalNode root)
    {
        if (
            root
                is not PhysicalMultiStatementNode
                {
                    Statements: [
                        PhysicalProjectNode
                        {
                            IsDistinct: false,
                            Input: PhysicalHashJoinNode
                            {
                                Kind: JoinKind.Inner,
                                Left: PhysicalSchemaScanNode,
                                Right: PhysicalSchemaScanNode,
                                GroupMaximum: null
                            } join
                        } producer,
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
            || id != binding.Source.ProducerId
            || producer.Fields.Length != final.Fields.Length
            || producer.Fields.Any(field => field.Expression is not ColumnRef { Stability: ColumnStability.Stable })
        )
            return root;

        var fields = new ProjectedField[final.Fields.Length];
        var used = new bool[fields.Length];
        for (var index = 0; index < fields.Length; index++)
        {
            var field = final.Fields[index];
            if (field.Expression is not ColumnRef target || Resolve(target) is not { } source || used[source])
                return root;
            used[source] = true;
            fields[index] = field with { Expression = producer.Fields[source].Expression };
        }

        var keys = new OrderField[sort.Keys.Length];
        for (var index = 0; index < keys.Length; index++)
        {
            var key = sort.Keys[index];
            if (key.Expression is not ColumnRef column || Resolve(column) is not { } source)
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
