namespace Musoq.Evaluator.IR.Execution;

public sealed record ExecutionOrderField(
    string FieldName,
    int OutputIndex,
    ExecutionTypeRef Type,
    bool Descending,
    Musoq.Runtime.Ordering.NullOrdering NullOrdering = Musoq.Runtime.Ordering.NullOrdering.Default
)
{
    internal ExecutionOrderField(
        string fieldName,
        int outputIndex,
        Type type,
        bool descending,
        Musoq.Runtime.Ordering.NullOrdering nullOrdering = Musoq.Runtime.Ordering.NullOrdering.Default
    )
        : this(fieldName, outputIndex, ExecutionClrBindingFactory.FromClr(type), descending, nullOrdering) { }
}
