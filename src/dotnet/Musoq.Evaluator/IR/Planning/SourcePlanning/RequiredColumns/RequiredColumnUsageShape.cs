using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using Musoq.Evaluator.IR.Bindings;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Logical;
using Musoq.Evaluator.IR.Logical.Nodes;

namespace Musoq.Evaluator.IR.Planning;

/// <summary>The logical inputs read by required-column analysis for the supported operators.</summary>
internal sealed class RequiredColumnUsageShape(CancellationToken cancellationToken, object?[]? expected = null)
{
    internal const int MaximumBytes = 128 * 1024;
    private static readonly ConditionalWeakTable<Type, TypeIdentity> TypeIdentities = new();
    private static long _nextTypeIdentity;
    private readonly List<object?>? _parts = expected is null ? [] : null;
    private int _estimatedBytes;
    private int _matchedParts;
    private bool _mismatch;

    public static object?[]? Capture(LogicalNode plan, CancellationToken cancellationToken, out int estimatedBytes)
    {
        var shape = new RequiredColumnUsageShape(cancellationToken);
        var supported = shape.AppendNode(plan);
        estimatedBytes = shape._estimatedBytes;
        return supported && estimatedBytes <= MaximumBytes ? shape._parts!.ToArray() : null;
    }

    public static bool Matches(LogicalNode plan, object?[] input, CancellationToken cancellationToken)
    {
        var shape = new RequiredColumnUsageShape(cancellationToken, input);
        return shape.AppendNode(plan) && !shape._mismatch && shape._matchedParts == input.Length;
    }

    private bool AppendNode(LogicalNode node)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_mismatch || _estimatedBytes > MaximumBytes)
            return false;

        Add(node.GetType());
        switch (node)
        {
            case SchemaScanNode scan:
                Add(scan.SchemaName);
                Add(scan.MethodName);
                Add(scan.SourceContextId);
                Add(scan.Alias);
                AddType(scan.BoundTable?.EntityType);
                AppendColumns(scan.OutputSchema);
                if (!AppendExpressions(scan.Arguments))
                    return false;
                break;
            case CteRefNode reference:
                Add(reference.CteName);
                Add(reference.Alias);
                AppendColumns(reference.OutputSchema);
                break;
            case CteNode cte:
                foreach (var definition in cte.Definitions)
                    Add(definition.Name);
                break;
            case ProjectNode project:
                Add(project.IsDistinct);
                Add(project.Fields.Length);
                foreach (var field in project.Fields)
                {
                    Add(field.OutputName);
                    if (!AppendExpression(field.Expression))
                        return false;
                }
                break;
            case FilterNode filter:
                if (!AppendExpression(filter.Predicate))
                    return false;
                break;
            case HavingFilterNode having:
                if (!AppendExpression(having.Predicate))
                    return false;
                break;
            case QualifyFilterNode qualify:
                if (!AppendExpression(qualify.Predicate))
                    return false;
                break;
            case SortNode sort:
                if (!AppendOrder(sort.Keys))
                    return false;
                break;
            case JoinNode join:
                Add(join.Kind);
                if (!AppendExpression(join.OnPredicate) || !AppendExpression(join.TieBreak?.Expression))
                    return false;
                break;
            case AggregateNode aggregate:
                if (!AppendExpressions(aggregate.GroupKeys))
                    return false;
                Add(aggregate.Bindings.Length);
                foreach (var binding in aggregate.Bindings)
                {
                    if (
                        !AppendExpressions(binding.SetArguments)
                        || !AppendExpression(binding.FilterPredicate)
                        || !AppendExpressions(binding.GetArguments)
                    )
                        return false;
                }
                break;
            case WindowNode window:
                Add(window.Registrations.Length);
                foreach (var registration in window.Registrations)
                {
                    if (
                        !AppendExpressions(registration.PartitionKeys)
                        || !AppendOrder(registration.OrderKeys)
                        || !AppendExpressions(registration.ValueArguments)
                        || !AppendExpression(registration.FilterPredicate)
                    )
                        return false;
                }
                break;
            case MultiStatementNode or SkipNode or TakeNode:
                break;
            default:
                return false;
        }

        Add(node.Children.Count);
        foreach (var child in node.Children)
            if (!AppendNode(child))
                return false;

        return true;
    }

    private bool AppendOrder(OrderField[] fields)
    {
        Add(fields.Length);
        foreach (var field in fields)
            if (!AppendExpression(field.Expression))
                return false;
        return true;
    }

    private bool AppendExpressions(IReadOnlyList<IrExpression> expressions)
    {
        Add(expressions.Count);
        foreach (var expression in expressions)
            if (!AppendExpression(expression))
                return false;
        return true;
    }

    private bool AppendExpression(IrExpression? expression)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_mismatch || _estimatedBytes > MaximumBytes)
            return false;
        if (expression is null)
        {
            Add(null);
            return true;
        }

        if (
            !IrExpressionTraversal.IsKnownExpressionKind(expression)
            || expression is SubqueryExpression or CteCollectionInput
        )
            return false;

        Add(expression.GetType());
        if (expression is ColumnRef column)
        {
            Add(column.Alias);
            Add(column.ColumnName);
        }

        foreach (var child in IrExpressionTraversal.Children(expression))
            if (!AppendExpression(child))
                return false;
        // Close the expression so adjacent arguments cannot be confused with children.
        Add(null);
        return true;
    }

    private void AppendColumns(OutputSchema output)
    {
        Add(output.Columns.Length);
        foreach (var column in output.Columns)
        {
            Add(column.Name);
            AddType(column.Type);
            AddType(column.SourceReadType);
            Add(column.IntendedTypeName);
            Add(column.EnumType?.Fingerprint);
        }
    }

    private void AddType(Type? type) =>
        Add(
            type is null
                ? null
                : TypeIdentities
                    .GetValue(type, static _ => new TypeIdentity(Interlocked.Increment(ref _nextTypeIdentity)))
                    .Id
        );

    private void Add(object? value)
    {
        if (_mismatch || _estimatedBytes > MaximumBytes)
            return;

        if (expected is not null)
        {
            _mismatch = _matchedParts >= expected.Length || !Equals(expected[_matchedParts], value);
            _matchedParts++;
            return;
        }

        _parts!.Add(value);
        _estimatedBytes += value is string text ? 32 + text.Length * sizeof(char) : 32;
    }

    private sealed record TypeIdentity(long Id);
}
