using Musoq.Evaluator.IR.Bindings;
using Musoq.Runtime.Ordering;

namespace Musoq.Evaluator.IR.Execution;

public sealed record ExecutionAsOfTieBreak(ExecutionExpression Key, bool Descending, NullOrdering NullOrdering);
