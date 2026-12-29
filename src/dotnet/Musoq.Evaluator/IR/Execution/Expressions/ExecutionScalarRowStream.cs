using Musoq.Evaluator.IR.Physical.Nodes;
using Musoq.Evaluator.IR.Planning;

namespace Musoq.Evaluator.IR.Execution;

public sealed record ExecutionScalarRowStream(ExecutionVariable Variable)
    : ExecutionExpression(ExecutionClrBindingFactory.FromClr(typeof(object)))
{
    internal static ExecutionScalarRowStream Create(PhysicalInterpretSourceNode source, string name) =>
        new(new ExecutionVariable(name, typeof(object)))
        {
            BatchMember = source.FieldReader?.Batch?.Expansion is null ? null : BinaryBatchLayout.RowsMember,
        };

    internal string? BatchMember { get; init; }
    internal string DisplayName => BatchMember is null ? Variable.Name : $"{Variable.Name}.{BatchMember}";
}
