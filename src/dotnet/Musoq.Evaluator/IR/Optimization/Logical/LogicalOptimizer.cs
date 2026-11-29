using Musoq.Evaluator.IR.Logical;

namespace Musoq.Evaluator.IR.Optimization.Logical;

internal sealed class LogicalOptimizer
{
    private static readonly PlanOptimizationRunner<LogicalNode> Normalizer = new(LogicalNormalizationGroup.Pipeline);
    private static readonly PlanOptimizationRunner<LogicalNode> Optimizer = new(LogicalOptimizationGroup.Pipeline);

    private readonly DiagnosticContext? _diagnosticContext;
    private readonly bool _enableConstantFolding;

    public LogicalOptimizer(bool enableConstantFolding = true, DiagnosticContext? diagnosticContext = null)
    {
        _enableConstantFolding = enableConstantFolding;
        _diagnosticContext = diagnosticContext;
    }

    public LogicalOptimizationResult Optimize(LogicalNode initialPlan)
    {
        ArgumentNullException.ThrowIfNull(initialPlan);

        var trace = new OptimizationTrace();
        var options = new OptimizationOptions { ConstantFoldingEnabled = _enableConstantFolding };
        var state = new OptimizationContextState { DiagnosticContext = _diagnosticContext };
        var analysisFacts = new OptimizationAnalysisFactSet();
        var normalizationResult = Normalizer.Run(
            initialPlan,
            new OptimizationContext(OptimizationStage.LogicalNormalization, trace, options, state, analysisFacts)
        );
        var optimizationResult = Optimizer.Run(
            normalizationResult.Plan,
            new OptimizationContext(OptimizationStage.LogicalOptimization, trace, options, state, analysisFacts)
        );

        return new LogicalOptimizationResult(initialPlan, optimizationResult.Plan, trace);
    }
}
