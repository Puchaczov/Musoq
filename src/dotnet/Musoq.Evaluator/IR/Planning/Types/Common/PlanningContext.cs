using System.Collections.Generic;
using System.Threading;
using Musoq.Evaluator.IR.Logical;
using Musoq.Evaluator.Utils;
using Musoq.Evaluator.Visitors.Helpers.CteDependencyGraph;
using Musoq.Parser.Nodes;
using Musoq.Schema;
using SchemaFromNode = Musoq.Parser.Nodes.From.SchemaFromNode;

namespace Musoq.Evaluator.IR.Planning;

internal sealed partial record PlanningContext(
    LogicalPlanningArtifacts LogicalArtifacts,
    CompilationOptions CompilationOptions,
    ISchemaProvider SchemaProvider,
    IReadOnlyDictionary<SchemaFromNode, ISchemaColumn[]> UsedSchemaColumns,
    IReadOnlyDictionary<SchemaFromNode, WhereNode> UsedWhereNodes,
    IReadOnlyDictionary<SchemaFromNode, SourcePlanRequest> SourcePlanRequestsBySource,
    IReadOnlyDictionary<string, ISchemaColumn[]> InferredColumns,
    IReadOnlyDictionary<string, IReadOnlySet<string>> UsedColumns,
    Scope? Scope,
    SchemaRegistry? SchemaRegistry,
    IPlanningShapeResolver ShapeResolver,
    CteExecutionPlan? CteExecutionPlan,
    SourceTransferCapabilities TargetSourceTransferCapabilities =
        SourceTransferCapabilities.QueryScopedRows | SourceTransferCapabilities.LogicalScalarReads,
    CancellationToken CancellationToken = default
)
{
    internal bool IsSubquery { get; init; }

    internal DiagnosticContext? Diagnostics { get; init; }

    internal Action<PlanningResult, PlanningContext>? ReportSourceDiagnostics { get; init; }

    internal RequiredColumnUsageTemplate? RequiredColumnTemplate { get; init; }

    internal Func<string, IDisposable>? BeginPhase { get; init; }

    public LogicalNode LogicalPlan => LogicalArtifacts.OptimizedLogicalPlan;
}
