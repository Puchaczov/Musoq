using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using Musoq.Evaluator.IR.Logical;

namespace Musoq.Evaluator.IR.Planning;

/// <summary>Owned by a single syntax template. Keys and results contain only detached planning data.</summary>
internal sealed class RequiredColumnUsageTemplate
{
    private object?[]? _input;
    private RequiredColumnUsageResult? _result;
    private bool _published;

    public int EstimatedBytes { get; private set; }

    public RequiredColumnUsageResult Resolve(
        LogicalNode plan,
        CancellationToken cancellationToken,
        Func<string, IDisposable>? beginPhase
    )
    {
        if (_published && _result is null)
            return RequiredColumnUsagePlanner.Plan(plan, cancellationToken);

        bool matches;
        using (beginPhase?.Invoke("semantic.column-usage-match"))
            matches = _input is { } input && RequiredColumnUsageShape.Matches(plan, input, cancellationToken);
        if (_result is { } result && matches)
        {
            using var phase = beginPhase?.Invoke("semantic.column-usage-copy");
            cancellationToken.ThrowIfCancellationRequested();
            return CopyArrays(result);
        }

        RequiredColumnUsageResult computed;
        using (beginPhase?.Invoke("semantic.column-usage-build"))
            computed = RequiredColumnUsagePlanner.Plan(plan, cancellationToken);
        if (!_published)
            PrepareSnapshot(plan, computed, cancellationToken);

        return computed;
    }

    public void Seal() => _published = true;

    private void PrepareSnapshot(
        LogicalNode plan,
        RequiredColumnUsageResult computed,
        CancellationToken cancellationToken
    )
    {
        var input = RequiredColumnUsageShape.Capture(plan, cancellationToken, out var estimatedInputBytes);
        if (input is null)
            return;

        var resultBytes =
            computed.UsagesBySourceId.Values.Sum(static usages => 128L * usages.Length)
            + computed.RequiredColumnsByAlias.Values.Sum(static columns => 64L * columns.Count)
            + computed.Decisions.Sum(static decision => 128L + 2L * decision.Reason.Length);
        if (estimatedInputBytes + resultBytes > RequiredColumnUsageShape.MaximumBytes)
            return;

        _input = input;
        _result = Freeze(computed);
        EstimatedBytes = (int)(estimatedInputBytes + resultBytes);
    }

    private static RequiredColumnUsageResult Freeze(RequiredColumnUsageResult computed) =>
        CopyArrays(computed) with
        {
            RequiredColumnsByAlias = new ReadOnlyDictionary<string, IReadOnlySet<string>>(
                computed.RequiredColumnsByAlias.ToDictionary(
                    static pair => pair.Key,
                    static pair => (IReadOnlySet<string>)new Utils.ReadOnlySet<string>(pair.Value),
                    StringComparer.OrdinalIgnoreCase
                )
            ),
            Decisions = Array.AsReadOnly(computed.Decisions.ToArray()),
        };

    private static RequiredColumnUsageResult CopyArrays(RequiredColumnUsageResult result) =>
        result with
        {
            UsagesBySourceId = result.UsagesBySourceId.ToDictionary(
                static pair => pair.Key,
                static pair => pair.Value.ToArray(),
                StringComparer.Ordinal
            ),
        };
}
