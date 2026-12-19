using Musoq.Runtime.Diagnostics;

namespace Musoq.Evaluator.Diagnostics;

public sealed record ExplainAnalyzeResult(
    long RowCount,
    QueryProfileSnapshot Profile,
    string ExecutionPlanText,
    string ExplainAnalyzeText
);
