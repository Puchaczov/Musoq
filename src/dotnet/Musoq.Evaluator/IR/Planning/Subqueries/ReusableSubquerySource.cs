using System.Collections.Generic;
using System.Text;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Physical.Nodes;
using Musoq.Runtime;
using Musoq.Schema;
using Musoq.Schema.Optimization;

namespace Musoq.Evaluator.IR.Planning.Subqueries;

internal sealed record QuantifiedSummaryPlan(
    string Identifier,
    string ReuseKey,
    string ArgumentIdentity,
    Type ValueType,
    QuantifiedComparison Comparison,
    bool All,
    bool Membership
);

internal static class ReusableSubquerySource
{
    public static bool IsExactNumber(Type type) =>
        type == typeof(int)
        || type == typeof(long)
        || type == typeof(decimal)
        || type == typeof(uint)
        || type == typeof(ulong)
        || type == typeof(byte)
        || type == typeof(sbyte)
        || type == typeof(short)
        || type == typeof(ushort);

    public static string? GetReuseKey(PlanningResult result, PhysicalSchemaScanNode scan) =>
        scan.Arguments.Length == 0 ? GetProviderPermission(result, scan) : null;

    internal static string? GetProviderPermission(PlanningResult result, PhysicalSchemaScanNode scan)
    {
        if (
            scan.PushedPredicates.Length != 0
            || scan.SourceContextId is not { } id
            || !result.Facts.SourcePlanning.SourcePlanResultsBySourceId.TryGetValue(id, out var source)
            || source.Replayability is not (RowStreamReplayability.Replayable or RowStreamReplayability.Materialized)
            || source.ExecutionPlan.Replayability != source.Replayability
            || string.IsNullOrWhiteSpace(source.EnumerationReuseKey)
            || source.AcceptedPredicate != null
            || source.AcceptedSkip != null
            || source.AcceptedTake != null
            || source.AcceptedComputedProjections.Count != 0
        )
            return null;
        return source.EnumerationReuseKey;
    }
}

internal sealed class QuantifiedSummaryPlanner
{
    private readonly record struct SummaryKey(
        string Schema,
        string Method,
        string Permission,
        string ArgumentIdentity,
        string Column,
        Type ColumnType,
        bool Membership
    );

    private readonly Dictionary<SummaryKey, string> _identifiers = [];

    // Inspect the bound scan. A parameter with an integral default is still variable at execution.
    private static string? FixedArguments(PhysicalSchemaScanNode scan)
    {
        if (scan.Arguments.Length == 0)
            return string.Empty;

        var identity = new StringBuilder();
        foreach (var argument in scan.Arguments)
        {
            if (
                argument
                    is not Literal { Value: sbyte or byte or short or ushort or int or uint or long or ulong } literal
                || literal.ReturnType != literal.Value.GetType()
            )
                return null;

            identity.Append(FormattableString.Invariant($"{literal.ReturnType}:{literal.Value};"));
        }
        return identity.ToString();
    }

    public QuantifiedSummaryPlan? TryPlan(SubqueryExpression query, PlanningResult result)
    {
        if (
            query.Kind is not (SubqueryResultKind.Any or SubqueryResultKind.All or SubqueryResultKind.In)
            || query.Bindings.Length != 0
            || query.Operand is not { } operand
            || result.PhysicalArtifacts.OptimizedPhysicalPlan
                is not PhysicalMultiStatementNode
                {
                    Statements: [
                        PhysicalProjectNode
                        {
                            IsDistinct: false,
                            Fields: [
                                {
                                    Expression: ColumnRef
                                    {
                                        Stability: ColumnStability.Stable,
                                        IsNullSafePath: false
                                    } field
                                },
                            ],
                            Input: PhysicalSchemaScanNode scan
                        },
                    ]
                }
            || !string.Equals(field.Alias, scan.Alias, StringComparison.OrdinalIgnoreCase)
            || ReusableSubquerySource.GetProviderPermission(result, scan) is not { } permission
            || FixedArguments(scan) is not { } arguments
        )
            return null;
        var type = Nullable.GetUnderlyingType(field.ReturnType) ?? field.ReturnType;
        if (
            !ReusableSubquerySource.IsExactNumber(type)
            || type != (Nullable.GetUnderlyingType(operand.ReturnType) ?? operand.ReturnType)
        )
            return null;
        QuantifiedComparison? operation = query.Comparison switch
        {
            BinaryOpKind.Equal => QuantifiedComparison.Equal,
            BinaryOpKind.NotEqual => QuantifiedComparison.NotEqual,
            BinaryOpKind.GreaterThan => QuantifiedComparison.GreaterThan,
            BinaryOpKind.GreaterOrEqual => QuantifiedComparison.GreaterOrEqual,
            BinaryOpKind.LessThan => QuantifiedComparison.LessThan,
            BinaryOpKind.LessOrEqual => QuantifiedComparison.LessOrEqual,
            _ => null,
        };
        if (operation is not { } comparison)
            return null;
        var all = query.Kind == SubqueryResultKind.All;
        var membership = all ? comparison == QuantifiedComparison.NotEqual : comparison == QuantifiedComparison.Equal;
        var key = new SummaryKey(
            scan.SchemaName,
            scan.MethodName,
            permission,
            arguments,
            field.ColumnName,
            field.ReturnType,
            membership
        );
        if (!_identifiers.TryGetValue(key, out var identifier))
            _identifiers[key] = identifier = query.Identifier;
        return new QuantifiedSummaryPlan(identifier, permission, arguments, type, comparison, all, membership);
    }
}
