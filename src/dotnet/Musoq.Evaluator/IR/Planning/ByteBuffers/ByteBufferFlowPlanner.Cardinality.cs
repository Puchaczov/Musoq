using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.Nodes;

namespace Musoq.Evaluator.IR.Planning;

internal sealed partial class ByteBufferFlowPlanner
{
    private readonly Dictionary<PhysicalPropertySourceNode, ByteBufferFlowValue?> _cardinality = new(
        ReferenceEqualityComparer.Instance
    );

    // A pure forwarding projection that keeps only columns from the left cannot
    // observe the byte values. Other consumers can still force full materialization.
    private void RegisterUnobservedElements(PhysicalProjectNode project)
    {
        if (
            project.Input
                is PhysicalNestedLoopApplyNode
                {
                    Kind: ApplyKind.Cross,
                    WithOrdinality: false,
                    ApplyPredicateMovementPlans.Count: 0,
                    Left: PhysicalCteRefNode left,
                    Right: PhysicalPropertySourceNode { PropertiesChain.Length: > 0 } property
                }
            && property.ResultType == typeof(byte[])
            && property.SourceAlias == left.Alias
            && project.Fields.All(field => field.Expression is ColumnRef column && column.Alias == left.Alias)
        )
            _cardinality[property] = null;
    }

    // A row context can carry an element even when no field references it.
    // Unknown operators and provider calls must keep the original enumeration.
    private bool IsContextFree(PhysicalNode node)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IEnumerable<IrExpression>? expressions = node switch
        {
            PhysicalMultiStatementNode or PhysicalCteRefNode or PhysicalPropertySourceNode => [],
            PhysicalNestedLoopApplyNode { ApplyPredicateMovementPlans.Count: 0 } => [],
            PhysicalInterpretSourceNode source => source.Arguments,
            PhysicalSchemaScanNode scan => scan.Arguments.Concat(scan.PushedPredicates),
            PhysicalProjectNode project => project.Fields.Select(field => field.Expression),
            PhysicalFilterNode filter => [filter.Predicate],
            PhysicalSortNode sort => sort.Keys.Select(key => key.Expression),
            PhysicalHashJoinNode join => join
                .BuildKeys.Concat(join.ProbeKeys)
                .Concat(join.Residual is { } residual ? [residual] : []),
            PhysicalSingleKeyAggregateNode aggregate =>
            [
                aggregate.GroupKey,
                .. aggregate.Bindings.SelectMany(binding =>
                    binding
                        .SetArguments.Concat(binding.GetArguments)
                        .Concat(binding.FilterPredicate is { } filter ? [filter] : [])
                ),
            ],
            _ => null,
        };
        return expressions is not null && expressions.All(Independent) && node.Children.All(IsContextFree);

        static bool Independent(IrExpression expression) =>
            expression is not (MethodCall or RowPresence or SubqueryExpression or CteCollectionInput or CteTableRef)
            && IrExpressionTraversal.Children(expression).All(Independent);
    }

    private bool TryObserveCardinality(PhysicalPropertySourceNode property, ByteBufferFlowBindings correlated)
    {
        if (!_cardinality.ContainsKey(property))
            return false;
        var path = string.Join(".", property.PropertiesChain.Select(part => part.PropertyName));
        var column = new ColumnRef(property.SourceAlias, path, typeof(byte[]));
        if (correlated.Resolve(column) is not { IsParsedField: true } field)
            return false;
        field.ObserveLength();
        _cardinality[property] = field;
        return true;
    }
}
