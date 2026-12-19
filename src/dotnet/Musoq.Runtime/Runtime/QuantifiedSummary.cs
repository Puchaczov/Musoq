using System.Collections.Generic;
using System.Threading;

namespace Musoq.Runtime;

public enum QuantifiedComparison
{
    Equal,
    NotEqual,
    GreaterThan,
    GreaterOrEqual,
    LessThan,
    LessOrEqual,
}

/// <summary>One demanded execution's summary of a stable, totally ordered numeric stream.</summary>
public sealed class QuantifiedSummary<T>
    where T : struct, IComparable<T>, IEquatable<T>
{
    private readonly HashSet<T>? _members;
    private T _minimum;
    private T _maximum;
    private bool _hasValue;
    private bool _hasNull;

    private QuantifiedSummary(bool membership) => _members = membership ? [] : null;

    public static QuantifiedSummary<T> Create(IEnumerable<T> rows, bool membership, CancellationToken token) =>
        Build(rows, static value => value, membership, token);

    public static QuantifiedSummary<T> Create(IEnumerable<T?> rows, bool membership, CancellationToken token) =>
        Build(rows, static value => value, membership, token);

    private static QuantifiedSummary<T> Build<TRow>(
        IEnumerable<TRow> rows,
        Func<TRow, T?> read,
        bool membership,
        CancellationToken token
    )
    {
        ArgumentNullException.ThrowIfNull(rows);
        token.ThrowIfCancellationRequested();
        var summary = new QuantifiedSummary<T>(membership);
        foreach (var row in rows)
        {
            token.ThrowIfCancellationRequested();
            if (read(row) is not { } value)
            {
                summary._hasNull = true;
                continue;
            }

            if (!summary._hasValue || value.CompareTo(summary._minimum) < 0)
                summary._minimum = value;
            if (!summary._hasValue || value.CompareTo(summary._maximum) > 0)
                summary._maximum = value;
            summary._hasValue = true;
            summary._members?.Add(value);
        }
        token.ThrowIfCancellationRequested();
        return summary;
    }

    /// <summary>Evaluate the left operand before opening the lazy right operand, even on its first use.</summary>
    public static bool? Evaluate(
        T? operand,
        Lazy<QuantifiedSummary<T>> summary,
        QuantifiedComparison comparison,
        bool all,
        CancellationToken token
    )
    {
        ArgumentNullException.ThrowIfNull(summary);
        token.ThrowIfCancellationRequested();
        return summary.Value.Reduce(operand, comparison, all);
    }

    private bool? Reduce(T? operand, QuantifiedComparison comparison, bool all)
    {
        if (!_hasValue)
            return _hasNull ? null : all;
        if (operand is not { } value)
            return null;
        var result = comparison switch
        {
            QuantifiedComparison.GreaterThan => value.CompareTo(all ? _maximum : _minimum) > 0,
            QuantifiedComparison.GreaterOrEqual => value.CompareTo(all ? _maximum : _minimum) >= 0,
            QuantifiedComparison.LessThan => value.CompareTo(all ? _minimum : _maximum) < 0,
            QuantifiedComparison.LessOrEqual => value.CompareTo(all ? _minimum : _maximum) <= 0,
            QuantifiedComparison.Equal => all ? AllEqual(value) : Contains(value),
            QuantifiedComparison.NotEqual => all ? !Contains(value) : !AllEqual(value),
            _ => throw new ArgumentOutOfRangeException(nameof(comparison)),
        };
        // A false ALL or a true ANY is decisive even if other rows contributed UNKNOWN.
        return result == all && _hasNull ? null : result;
    }

    private bool AllEqual(T value) => _minimum.Equals(value) && _maximum.Equals(value);

    private bool Contains(T value) =>
        (_members ?? throw new InvalidOperationException("Membership was not requested for this summary.")).Contains(
            value
        );
}
