namespace Musoq.Evaluator.IR.CodeGeneration;

public enum QueryResultRowPathKind
{
    Unknown,
    DirectRows,
    OrderedParallelRows,
    BufferedRows,
}
