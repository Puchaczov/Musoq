namespace Musoq.Evaluator.IR.Execution;

public sealed record ExecutionWindowOrderKey(
    ExecutionExpression Expression,
    bool Descending,
    Musoq.Runtime.Ordering.NullOrdering NullOrdering = Musoq.Runtime.Ordering.NullOrdering.Default
);
