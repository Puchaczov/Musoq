namespace Musoq.Evaluator.IR.Execution;

internal sealed record TypedStoredTableResult(
    int TableIndex,
    GeneratedRowShape RowShape,
    ExecutionStoredTableRepresentationKind Kind = ExecutionStoredTableRepresentationKind.GeneratedRowList,
    StoredNumericConsumer? NumericConsumer = null,
    OrderedStoredRows? OrderedRows = null
);
