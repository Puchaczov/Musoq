using System.Linq;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.Nodes;
using Musoq.Plugins;
using Musoq.Runtime;

namespace Musoq.Evaluator.IR.Planning;

internal static partial class SingleUsePipelinePlanner
{
    // The projected rows have a single consumer. Only move total scalar checks
    // and the built-in row counter across the parse barrier. A direct field
    // of a generated child is a stored value. General path navigation, user
    // code and regex fallbacks can throw or observe the order of reads.
    private static PhysicalProjectNode? FuseScalarCount(
        PhysicalMultiStatementNode plan,
        int index,
        PhysicalProjectNode producer,
        PhysicalProjectNode consumer
    )
    {
        if (
            producer.Input
                is not PhysicalNestedLoopApplyNode
                {
                    Kind: ApplyKind.Cross,
                    WithOrdinality: false,
                    Left: PhysicalSchemaScanNode,
                    Right: PhysicalInterpretSourceNode { ReuseScalarReader: true },
                    ApplyPredicateMovementPlans.Count: 0
                } apply
            || consumer.Input
                is not PhysicalSingleKeyAggregateNode
                {
                    GroupKey: Literal,
                    Bindings: [{ Kernel: { Inline: true } kernel, ParentDepth: 0, FilterPredicate: null } binding],
                    Input: PhysicalFilterNode { Input: PhysicalCteRefNode rows } filter
                } aggregate
            || kernel.KernelType != typeof(CountAllAggregateKernel)
            || kernel.DeclarationMethod.DeclaringType != typeof(LibraryBase)
            || !binding.SetArguments.All(static arg => arg is Literal or WildcardLiteral)
            || !binding.GetArguments.All(static arg => arg is Literal or WildcardLiteral)
            || !SingleConsumer.IsOnlyConsumer(plan, index, rows)
        )
            return null;

        var rewrite = new ForwardedColumns(producer.Fields, rows.Alias, null, allowTextMembers: true);
        var predicate = rewrite.Visit(filter.Predicate);
        if (!rewrite.Valid || !IsTotalComparison(predicate))
            return null;

        var grouped = new PhysicalSingleKeyAggregateNode(
            aggregate.GroupKey,
            aggregate.GroupKeyName,
            aggregate.GroupKeyType,
            aggregate.Bindings,
            new PhysicalFilterNode(predicate, apply)
        )
        {
            InitializeConstantGroup = aggregate.InitializeConstantGroup,
        };
        return new PhysicalProjectNode(consumer.Fields, grouped) { IsDistinct = consumer.IsDistinct };
    }

    private static bool IsTotalComparison(IrExpression expression) =>
        expression switch
        {
            IsNullCheck { Expression: ColumnRef } => true,
            BinaryOp
            {
                Kind: BinaryOpKind.Equal or BinaryOpKind.NotEqual,
                Left: ColumnRef,
                Right: Literal { Value: string }
            } => true,
            BinaryOp
            {
                Kind: BinaryOpKind.Equal or BinaryOpKind.NotEqual,
                Left: Literal { Value: string },
                Right: ColumnRef
            } => true,
            BinaryOp { Kind: BinaryOpKind.And or BinaryOpKind.Or } op => IsTotalComparison(op.Left)
                && IsTotalComparison(op.Right),
            PatternMatch
            {
                Kind: PatternKind.Like,
                Expression: ColumnRef,
                Pattern: Literal { Value: string pattern }
            } => LikePatternClassifier.IsUncasedUnicode(
                pattern,
                LikePatternClassifier.Classify(pattern).Classification
            ),
            _ => false,
        };
}
