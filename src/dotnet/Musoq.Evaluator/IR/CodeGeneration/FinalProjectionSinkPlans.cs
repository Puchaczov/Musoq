namespace Musoq.Evaluator.IR.CodeGeneration;

internal sealed record FinalProjectionSinkPlans(
    FinalProjectionSinkPlan DynamicDirectProjection,
    FinalProjectionSinkPlan TypedDirectProjection,
    FinalProjectionSinkPlan TypedPostOperations,
    FinalOutputPlan StreamOutput,
    FinalOutputPlan TypedOutput
);
