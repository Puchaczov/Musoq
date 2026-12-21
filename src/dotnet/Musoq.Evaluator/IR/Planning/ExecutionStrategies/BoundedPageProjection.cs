using System.Linq;
using Musoq.Evaluator.IR.Analysis;
using Musoq.Evaluator.IR.Bindings;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.Nodes;
using Musoq.Plugins;

namespace Musoq.Evaluator.IR.Planning;

/// <summary>Keep immutable string inputs in the bounded records. Source reads stay in scan order.</summary>
internal sealed record BoundedPageProjection(BoundaryRowShapeKind Kind, PhysicalProjectNode Project, int[] Indexes)
{
    public static BoundedPageProjection? Select(PhysicalNode? root)
    {
        if (root is PhysicalMultiStatementNode { Statements: [var statement] })
            root = statement;
        return root switch
        {
            PhysicalTopNNode { Input: PhysicalProjectNode project } top => Select(
                BoundaryRowShapeKind.TopN,
                project,
                top.Keys
            ),
            PhysicalTopOffsetNode { Input: PhysicalProjectNode project } page => Select(
                BoundaryRowShapeKind.TopOffset,
                project,
                page.Keys
            ),
            _ => null,
        };
    }

    private static BoundedPageProjection? Select(
        BoundaryRowShapeKind kind,
        PhysicalProjectNode project,
        OrderField[] keys
    )
    {
        if (
            project.IsDistinct
            || project.Fields.Where((field, index) => field.OutputIndex != index).Any()
            || project.Input is not PhysicalSchemaScanNode { PushedPredicates.Length: 0 }
            || keys.Any(key => key.Expression is not ColumnRef || !ExpressionStabilityAnalyzer.IsStable(key.Expression))
            || project.Fields.Any(field =>
                !ExpressionStabilityAnalyzer.IsStable(field.Expression)
                || (field.Expression is not ColumnRef && !IsInvariantCase(field.Expression))
            )
        )
            return null;

        var indexes = project
            .Fields.Where(field =>
                IsInvariantCase(field.Expression)
                && !keys.Any(key =>
                    key.ProjectedOutputIndex == field.OutputIndex
                    || key.Expression is ColumnRef column
                        && string.Equals(column.ColumnName, field.OutputName, StringComparison.OrdinalIgnoreCase)
                )
            )
            .Select(field => field.OutputIndex)
            .ToArray();
        return indexes.Length == 0 ? null : new(kind, project, indexes);
    }

    // Only the already bound, null-propagating built-ins are total. A plugin with
    // the same name or an injected context has no such guarantee.
    private static bool IsInvariantCase(IrExpression expression) =>
        expression is MethodCall { Arguments: [ColumnRef input] } call
        && input.ReturnType == typeof(string)
        && call.Method.DeclaringType == typeof(LibraryBase)
        && call.Method.Name is nameof(LibraryBase.ToUpperInvariant) or nameof(LibraryBase.ToLowerInvariant);

    public RowWidthPruningPlan Apply(BoundaryRowShapePlan boundary) =>
        new(
            boundary.BoundaryId,
            Kind,
            RowWidthPruningStrategy.Applied,
            boundary.FutureDroppableColumns,
            boundary.BoundaryOnlyColumns,
            PlanningConfidence.High,
            "Keep immutable string inputs through bounded ordering and evaluate output-only invariant casing on the selected page."
        )
        {
            PageProjection = this,
            RetainedColumns = boundary.NeededAfterBoundaryColumns,
        };
}
