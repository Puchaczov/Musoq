namespace Musoq.Evaluator.IR.Execution;

public sealed record ExecutionCollectionCountCapacityHint(ExecutionVariable Collection) : ExecutionCapacityHint
{
    internal bool UsePartitionCount { get; init; }
}
