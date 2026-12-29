namespace Musoq.Evaluator.IR.Execution;

public sealed record ExecutionFullOrderRecordSelection : ExecutionOrderRecordSelection
{
    internal ExecutionOrderField? IntegerKey { get; init; }
}
