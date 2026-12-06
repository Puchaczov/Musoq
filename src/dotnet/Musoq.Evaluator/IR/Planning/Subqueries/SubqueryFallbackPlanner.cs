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
        Decisions.Add(
            new PlanningDecision(
                PlanningDecisionCategory.SubqueryStrategy,
                "CorrelatedSubqueryFallback",
                node.Identifier,
                "Apply",
                PlanningConfidence.High,
                "The typed inner plan executes for the current outer binding only when its expression is demanded."
            )
        );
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
                CanStreamScalar(node.Kind, result.PhysicalArtifacts.OptimizedPhysicalPlan)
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
