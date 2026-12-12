using Musoq.Runtime.Tables;

namespace Musoq.Evaluator.IR.Execution;

public sealed record ExecutionStoredTable(int TableIndex)
    : ExecutionExpression(ExecutionClrBindingFactory.FromClr(typeof(Table)));
