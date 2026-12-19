namespace Musoq.Evaluator.IR.CodeGeneration;

public enum FinalResultSinkKind
{
    Metadata,
    RowEnumerable,
    TypedSerialEnumerable,
    TypedParallelStream,
    GeneratedRowParallelStream,
}
