using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.IR.Bindings;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.Nodes;
using Musoq.Schema;

namespace Musoq.Evaluator.IR.Planning;

// Forward stable inputs to compatible operators. Preserve the binary read and
// hash build barriers and retain the original identifiers of surviving producers.
internal static partial class SingleUsePipelinePlanner
{
    internal static PhysicalMultiStatementNode Plan(PhysicalMultiStatementNode plan, bool summarizeJoins = false)
    {
        var kept = new List<int>();
        var output = new List<PhysicalNode>();
        for (var i = 0; i < plan.Statements.Length; i++)
        {
            if (i + 2 < plan.Statements.Length && FuseBinaryReduction(plan, i) is { } reduction)
            {
                i += 2;
                kept.Add(i);
                output.Add(reduction);
                continue;
            }

            var next = plan.Statements[i];
            if (
                i > 0
                && output[^1] is PhysicalProjectNode { IsDistinct: false } producer
                && producer.Fields.All(field => field.Expression is ColumnRef)
                && next is PhysicalProjectNode consumer
                && Fuse(plan, i - 1, producer, consumer, summarizeJoins) is { } fused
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
        PhysicalProjectNode consumer,
        bool summarizeJoins
    )
    {
        if (FuseScalarCount(plan, index, producer, consumer) is { } count)
            return count;
        if (summarizeJoins && FuseJoinCount(plan, index, producer, consumer) is { } joinedCount)
            return joinedCount;
        if (
            producer.Input
                is PhysicalNestedLoopApplyNode { Right: PhysicalPropertySourceNode { UsesCardinality: true } } expansion
            && consumer.Input
                is PhysicalNestedLoopApplyNode
                {
                    Left: PhysicalCteRefNode input,
                    Right: PhysicalInterpretSourceNode { ReuseRepeatedText: true } reader
                } apply
            && SingleConsumer.IsOnlyConsumer(plan, index, input)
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
            consumer.Input is PhysicalSingleKeyAggregateNode { Input: PhysicalCteRefNode rows } aggregate
            && TryAggregateInput(plan, index, producer, out var aggregateInput)
            && (
                aggregateInput is PhysicalHashJoinNode { Left: PhysicalCteRefNode }
                || (
                    aggregate.GroupKey is ColumnRef { Stability: ColumnStability.Stable }
                    && aggregate.Bindings.All(static binding =>
                        binding.SetArguments.All(static argument =>
                            argument is ColumnRef { Stability: ColumnStability.Stable } or Literal or WildcardLiteral
                        )
                    )
                )
            )
            && aggregate.Bindings.All(binding =>
                binding.Kernel is { Inline: true } kernel
                && kernel.DeclarationMethod.DeclaringType == typeof(Musoq.Plugins.LibraryBase)
                && binding.ParentDepth == 0
                && binding.FilterPredicate is null
            )
            && SingleConsumer.IsOnlyConsumer(plan, index, rows)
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
                aggregateInput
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

    private static bool TryAggregateInput(
        PhysicalMultiStatementNode plan,
        int index,
        PhysicalProjectNode producer,
        out PhysicalNode source
    )
    {
        source = producer.Input;
        if (
            source
            is PhysicalNestedLoopApplyNode
                {
                    Kind: ApplyKind.Cross,
                    WithOrdinality: false,
                    Left: PhysicalSchemaScanNode,
                    Right: PhysicalPropertySourceNode or PhysicalInterpretSourceNode
                }
                or PhysicalHashJoinNode
                {
                    Kind: JoinKind.Inner,
                    Left: PhysicalSchemaScanNode,
                    Right: PhysicalSchemaScanNode,
                    GroupMaximum: null
                }
        )
            return producer.Fields.All(static field =>
                field.Expression is ColumnRef { Stability: ColumnStability.Stable }
            );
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
            && SingleConsumer.IsOnlyConsumer(plan, index - 1, left)
            && producer.Fields.All(field => field.Expression is ColumnRef column && column.Alias == left.Alias)
        )
        {
            source = join with
            {
                // The single consumer can index projected rows during expansion. Only built-in
                // keys may be hashed before the probe provider is opened.
                BuildFromProducer =
                    join.BuildKeys is [ColumnRef key]
                    && key.Alias == left.Alias
                    && (key.ReturnType == typeof(string) || key.ReturnType.IsPrimitive)
                    && join.ProbeKeys is [ColumnRef probe]
                    && probe.ReturnType == key.ReturnType,
            };
            return true;
        }
        return false;
    }

    private sealed class ForwardedColumns(
        ProjectedField[] fields,
        string alias,
        string? retainedAlias,
        bool allowTextMembers = false,
        bool allowBinaryMembers = false
    ) : IrExpressionRewriter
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
                && parent.ReturnType == typeof(object)
            )
            {
                if (parent.ColumnName == field.OutputName)
                    return node with { Alias = parent.Alias, SourceColumnIndex = null };
                if (
                    (allowTextMembers && node.ReturnType == typeof(string) || allowBinaryMembers)
                    && $"{parent.Alias}.{parent.ColumnName}" == field.OutputName
                    && name.AsSpan(field.OutputName.Length + 1).IndexOfAny('.', '[') < 0
                )
                    return node with
                    {
                        Alias = parent.Alias,
                        ColumnName = parent.ColumnName + name[field.OutputName.Length..],
                        SourceColumnIndex = null,
                    };
            }
            Valid = false;
            return node;
        }
    }
}
