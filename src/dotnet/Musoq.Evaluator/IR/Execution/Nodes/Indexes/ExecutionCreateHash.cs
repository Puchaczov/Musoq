namespace Musoq.Evaluator.IR.Execution;

internal enum ExecutionHashStorage
{
    Rows,
    GroupMaximum,
    MatchCount,
    MatchCount64,
}

public sealed record ExecutionCreateHash(
    ExecutionVariable Hash,
    ExecutionTypeRef KeyType,
    ExecutionTypeRef RowType,
    ExecutionCapacityHint? CapacityHint = null,
    string? GeneratedRowTypeName = null
) : ExecutionNode
{
    internal ExecutionHashStorage Storage { get; init; }

    internal ExecutionCreateHash(
        ExecutionVariable hash,
        Type keyType,
        Type rowType,
        ExecutionCapacityHint? capacityHint = null,
        string? generatedRowTypeName = null
    )
        : this(
            hash,
            ExecutionClrBindingFactory.FromClr(keyType),
            ExecutionClrBindingFactory.FromClr(rowType),
            capacityHint,
            generatedRowTypeName
        ) { }
}
