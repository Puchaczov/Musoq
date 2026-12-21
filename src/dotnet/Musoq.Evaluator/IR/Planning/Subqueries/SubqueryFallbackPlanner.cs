using System.Collections.Generic;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Logical;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Logical.Rewriting;
using Musoq.Evaluator.IR.Optimization.Logical;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.Nodes;

namespace Musoq.Evaluator.IR.Planning.Subqueries;

internal sealed class SubqueryFallbackPlanner(PlanningContext context) : IrExpressionRewriter
{
    internal List<PlanningDecision> Decisions { get; } = [];

    private List<SourcePlanningFacts>? _nestedSources;
    private List<SubqueryReuseContract>? _reuseContracts;
    private readonly QuantifiedSummaryPlanner _summaries = new();

    // Keep optimization and diagnostics local to each query. Activation needs every source
    // because fallback expressions execute against the containing query's runtime context.
    internal PlanningResult IncludeNestedSources(PlanningResult result)
    {
        if (_reuseContracts != null)
            result = result with { SubqueryReuse = _reuseContracts.AsReadOnly() };
        if (_nestedSources is null)
            return result;

        var sources = result.Facts.SourcePlanning;
        var combined = sources with
        {
            SourcePlanRequestsBySourceId = Merge(
                sources.SourcePlanRequestsBySourceId,
                static s => s.SourcePlanRequestsBySourceId
            ),
            SourcePlanResultsBySourceId = Merge(
                sources.SourcePlanResultsBySourceId,
                static s => s.SourcePlanResultsBySourceId
            ),
            SourceDescriptorsBySourceId = Merge(
                sources.SourceDescriptorsBySourceId,
                static s => s.SourceDescriptorsBySourceId
            ),
        };
        return result with { Facts = result.Facts with { SourcePlanning = combined } };

        IReadOnlyDictionary<string, T> Merge<T>(
            IReadOnlyDictionary<string, T> outer,
            Func<SourcePlanningFacts, IReadOnlyDictionary<string, T>> select
        )
        {
            var merged = new Dictionary<string, T>(outer, StringComparer.Ordinal);
            foreach (var nested in _nestedSources)
            foreach (var entry in select(nested))
                merged.TryAdd(entry.Key, entry.Value);
            return merged;
        }
    }

    internal LogicalNode Rewrite(LogicalNode node)
    {
        var rewritten = LogicalPlanRewriter.RewriteChildren(node, Rewrite);
        if (
            rewritten
                is FilterNode
                {
                    Predicate: BinaryOp
                    {
                        Kind: BinaryOpKind.Equal,
                        Left: SubqueryExpression query,
                        Right: Literal { Value: true }
                    }
                } filter
            && QuantifiedSourceFilter.TryCreateJoin(filter, query) is { } join
        )
        {
            Decisions.Add(
                new PlanningDecision(
                    PlanningDecisionCategory.SubqueryStrategy,
                    "QuantifiedSourceFilter",
                    query.Identifier,
                    join.Kind.ToString(),
                    PlanningConfidence.High,
                    "The bound filter compares independent stable columns from two source scans."
                )
            );
            return join;
        }
        return LogicalPlanRewriter.RewriteLocalExpressions(rewritten, Visit);
    }

    protected override IrExpression VisitSubquery(SubqueryExpression node)
    {
        context.CancellationToken.ThrowIfCancellationRequested();
        var query = node.Kind == SubqueryResultKind.Exists ? ExistsProjection.Prepare(node.Query) : node.Query;
        var optimized = new LogicalOptimizer(
            context.CompilationOptions.UseConstantFolding,
            context.Diagnostics
        ).Optimize(query);
        var nestedContext = context with
        {
            IsSubquery = true,
            LogicalArtifacts = new LogicalPlanningArtifacts(
                optimized.InitialPlan,
                optimized.OptimizedPlan,
                optimized.Trace
            ),
        };
        var result = new QueryPlanner().Plan(nestedContext);
        if (result.Facts.SourcePlanning.SourcePlanResultsBySourceId.Count > 0)
            (_nestedSources ??= []).Add(result.Facts.SourcePlanning);
        var summary = _summaries.TryPlan(node, result);
        var lookup = OrderedLookupPlanner.TryPlan(node, result);
        var (rule, strategy, reason) = (summary, lookup) switch
        {
            (_, not null) => (
                "OrderedScalarLookup",
                "AsOfIndex",
                "Build an ordered index on first demand and probe the nearest qualifying scalar row."
            ),
            (not null, _) => (
                "QuantifiedSummary",
                summary.Membership ? "Membership" : "Extrema",
                "Summarize a stable, explicitly reusable independent numeric stream once on first demand."
            ),
            _ => (
                "CorrelatedSubqueryFallback",
                "Apply",
                "The typed inner plan executes for the current outer binding only when its expression is demanded."
            ),
        };
        Decisions.Add(
            new PlanningDecision(
                PlanningDecisionCategory.SubqueryStrategy,
                rule,
                node.Identifier,
                strategy,
                PlanningConfidence.High,
                reason
            )
        );
        // Record Apply too. An older artifact with no permission checks must never
        // supply a reusable implementation when the current plan requires Apply.
        (_reuseContracts ??= []).Add(
            new(node.Identifier, strategy, summary?.ReuseKey ?? lookup?.ReuseKey, summary?.ArgumentIdentity)
        );
        _reuseContracts.AddRange(result.SubqueryReuse);
        Decisions.AddRange(result.Decisions);
        var rewritten = (SubqueryExpression)base.VisitSubquery(node);
        return rewritten with
        {
            Planning = new SubqueryPlanningArtifacts(
                result,
                context.ShapeResolver,
                context.CompilationOptions,
                context.SchemaRegistry,
                context.CteExecutionPlan,
                CanStreamScalar(node.Kind, result.PhysicalArtifacts.OptimizedPhysicalPlan),
                summary,
                lookup
            ),
        };
    }

    private static bool CanStreamScalar(SubqueryResultKind kind, PhysicalNode physicalPlan)
    {
        if (kind is not (SubqueryResultKind.In or SubqueryResultKind.Any or SubqueryResultKind.All))
            return false;

        return physicalPlan
                is PhysicalMultiStatementNode
                {
                    Statements: [PhysicalProjectNode { Fields.Length: 1, IsDistinct: false } project],
                }
            && project.Input is (PhysicalSchemaScanNode or PhysicalFilterNode { Input: PhysicalSchemaScanNode });
    }
}
