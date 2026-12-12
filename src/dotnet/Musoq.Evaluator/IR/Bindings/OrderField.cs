using Musoq.Evaluator.IR.Expressions;
using Musoq.Runtime.Ordering;

namespace Musoq.Evaluator.IR.Bindings;

public sealed record OrderField(
    IrExpression Expression,
    bool Descending,
    NullOrdering NullOrdering = NullOrdering.Default
)
{
    internal int? ProjectedOutputIndex { get; init; }
}
