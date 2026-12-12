using System.Linq;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.Nodes;

namespace Musoq.Evaluator.IR.Planning;

internal sealed partial class ByteBufferFlowPlanner
{
    // Repeated rows carry the same stored string. Only the simple delimited reader
    // produces exclusively immutable fields without observable status callbacks.
    private static PhysicalMultiStatementNode PlanRepeatedText(PhysicalMultiStatementNode plan)
    {
        PhysicalNode[]? updated = null;
        for (var i = 1; i < plan.Statements.Length; i++)
        {
            if (
                plan.Statements[i - 1]
                    is not PhysicalProjectNode
                    {
                        IsDistinct: false,
                        Input: PhysicalNestedLoopApplyNode
                        {
                            Right: PhysicalPropertySourceNode { UsesCardinality: true }
                        }
                    }
                || plan.Statements[i]
                    is not PhysicalProjectNode
                    {
                        Input: PhysicalNestedLoopApplyNode
                        {
                            Kind: ApplyKind.Cross,
                            WithOrdinality: false,
                            Left: PhysicalCteRefNode { IntermediateProducerId: { } identity } left,
                            Right: PhysicalInterpretSourceNode
                            {
                                Kind: InterpretSourceKind.Parse,
                                FieldReader: { IsText: true, ProjectsCaptures: false },
                                Arguments: [ColumnRef text]
                            } source
                        } apply
                    } project
                || text.Alias != left.Alias
                || text.ReturnType != typeof(string)
                || !plan.IntermediateProducers.Any(producer =>
                    producer.StatementIndex == i - 1 && producer.Source.ProducerId == identity
                )
            )
                continue;
            updated ??= (PhysicalNode[])plan.Statements.Clone();
            updated[i] = new PhysicalProjectNode(
                project.Fields,
                new PhysicalNestedLoopApplyNode(apply.Kind, left, source with { ReuseRepeatedText = true })
            )
            {
                IsDistinct = project.IsDistinct,
            };
        }
        return updated is null ? plan : plan with { Statements = updated };
    }
}
