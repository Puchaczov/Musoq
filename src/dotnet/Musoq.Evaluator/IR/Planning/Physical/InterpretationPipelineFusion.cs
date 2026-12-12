using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.IR.Bindings;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.Nodes;

namespace Musoq.Evaluator.IR.Planning;

// Only called after context-free cardinality analysis. Preserve the binary read
// and hash build barriers. Forward values directly across single-use boundaries.
internal static class InterpretationPipelineFusion
{
    internal static PhysicalMultiStatementNode Plan(PhysicalMultiStatementNode plan)
    {
        var kept = new List<int>();
        var output = new List<PhysicalNode>();
        for (var i = 0; i < plan.Statements.Length; i++)
        {
            var next = plan.Statements[i];
            if (
                i > 0
                && output[^1] is PhysicalProjectNode { IsDistinct: false } producer
                && producer.Fields.All(field => field.Expression is ColumnRef)
                && next is PhysicalProjectNode consumer
                && Fuse(plan, i - 1, producer, consumer) is { } fused
            )
            {
                kept.RemoveAt(kept.Count - 1);
                output.RemoveAt(output.Count - 1);
                next = fused;
            }
            kept.Add(i);
            output.Add(next);
        }
        return kept.Count == plan.Statements.Length
            ? plan
            : plan with
            {
                Statements = output.ToArray(),
                IntermediateProducers = IntermediateSourceProducers.Remap(plan, kept),
            };
    }

    private static PhysicalNode? Fuse(
        PhysicalMultiStatementNode plan,
        int index,
        PhysicalProjectNode producer,
        PhysicalProjectNode consumer
    )
    {
        if (
            producer.Input
                is PhysicalNestedLoopApplyNode { Right: PhysicalPropertySourceNode { UsesCardinality: true } } expansion
            && consumer.Input
                is PhysicalNestedLoopApplyNode
                {
                    Left: PhysicalCteRefNode input,
                    Right: PhysicalInterpretSourceNode { ReuseRepeatedText: true } reader
                } apply
            && IsOnlyConsumer(plan, index, input)
        )
        {
            var rewrite = new ForwardedColumns(producer.Fields, input.Alias, reader.Alias);
            var source = reader with { Arguments = reader.Arguments.Select(rewrite.Visit).ToArray() };
            var fields = rewrite.Fields(consumer);
            if (rewrite.Valid)
                return new PhysicalProjectNode(fields, new PhysicalNestedLoopApplyNode(apply.Kind, expansion, source))
                {
                    IsDistinct = consumer.IsDistinct,
                };
        }
        if (
            producer.Input
                is PhysicalHashJoinNode
                {
                    Kind: JoinKind.Inner,
                    Left: PhysicalCteRefNode left,
                    Right: PhysicalSchemaScanNode,
                    Residual: null,
                    GroupMaximum: null
                } join
            && index > 0
            && plan.Statements[index - 1]
                is PhysicalProjectNode
                {
                    Input: PhysicalNestedLoopApplyNode
                    {
                        Right: PhysicalInterpretSourceNode { ReuseRepeatedText: true }
                    }
                }
            && IsOnlyConsumer(plan, index - 1, left)
            && producer.Fields.All(field => field.Expression is ColumnRef column && column.Alias == left.Alias)
            && consumer.Input is PhysicalSingleKeyAggregateNode { Input: PhysicalCteRefNode rows } aggregate
            && aggregate.Bindings.All(binding =>
                binding.Kernel is { Inline: true } kernel
                && kernel.DeclarationMethod.DeclaringType == typeof(Musoq.Plugins.LibraryBase)
                && binding.ParentDepth == 0
                && binding.FilterPredicate is null
            )
            && IsOnlyConsumer(plan, index, rows)
        )
        {
            var rewrite = new ForwardedColumns(producer.Fields, rows.Alias, null);
            var grouped = new PhysicalSingleKeyAggregateNode(
                rewrite.Visit(aggregate.GroupKey),
                aggregate.GroupKeyName,
                aggregate.GroupKeyType,
                aggregate
                    .Bindings.Select(binding =>
                        binding with
                        {
                            SetArguments = binding.SetArguments.Select(rewrite.Visit).ToArray(),
                            GetArguments = binding.GetArguments.Select(rewrite.Visit).ToArray(),
                        }
                    )
                    .ToArray(),
                join with
                {
                    // The single consumer can index projected rows during expansion. Only built-in
                    // keys may be hashed before the probe provider is opened.
                    BuildFromProducer =
                        join.BuildKeys is [ColumnRef key]
                        && key.Alias == left.Alias
                        && (key.ReturnType == typeof(string) || key.ReturnType.IsPrimitive)
                        && join.ProbeKeys is [ColumnRef probe]
                        && probe.ReturnType == key.ReturnType,
                }
            )
            {
                InitializeConstantGroup = aggregate.InitializeConstantGroup,
            };
            var fields = rewrite.Fields(consumer);
            if (rewrite.Valid)
                return new PhysicalProjectNode(fields, grouped) { IsDistinct = consumer.IsDistinct };
        }
        return null;
    }

    private static bool IsOnlyConsumer(PhysicalMultiStatementNode plan, int index, PhysicalCteRefNode input) =>
        input.IntermediateProducerId is { } id
        && plan.IntermediateProducers.Where(p => p.StatementIndex == index).ToArray() is [var producer]
        && producer.Source.ProducerId == id
        && Count(plan, id) == 1;

    private static int Count(PhysicalNode node, IntermediateProducerId id) =>
        node is PhysicalCteRefNode reference
            ? reference.IntermediateProducerId == id
                ? 1
                : 0
            : node.Children.Sum(child => Count(child, id));

    private sealed class ForwardedColumns(ProjectedField[] fields, string alias, string? retainedAlias)
        : IrExpressionRewriter
    {
        internal bool Valid { get; private set; } = true;

        internal ProjectedField[] Fields(PhysicalProjectNode project) =>
            project.Fields.Select(field => field with { Expression = Visit(field.Expression) }).ToArray();

        protected override IrExpression VisitColumnRef(ColumnRef node)
        {
            if (retainedAlias is not null && node.Alias == retainedAlias)
                return node;
            var name =
                node.Alias == alias || string.IsNullOrEmpty(node.Alias)
                    ? node.ColumnName
                    : $"{node.Alias}.{node.ColumnName}";
            if (
                fields.Where(f => f.OutputName == name).ToArray() is [{ Expression: ColumnRef value }]
                && value.ReturnType == node.ReturnType
            )
                return value;
            // Nested interpreter members bind as a path on the stored parent.
            if (
                node.Alias == alias
                && fields.Where(field => name.StartsWith(field.OutputName + ".", StringComparison.Ordinal)).ToArray()
                    is [{ Expression: ColumnRef parent } field]
                && parent.ColumnName == field.OutputName
                && parent.ReturnType == typeof(object)
            )
                return node with { Alias = parent.Alias, SourceColumnIndex = null };
            Valid = false;
            return node;
        }
    }
}
