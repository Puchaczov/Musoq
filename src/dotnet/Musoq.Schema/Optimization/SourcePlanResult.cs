using System.Collections.Generic;
using System.Linq;

namespace Musoq.Schema.Optimization;

/// <summary>Validated accepted/residual source operations and execution metadata.</summary>
public sealed record SourcePlanResult
{
    private IReadOnlyList<SourceComputedProjection> _acceptedComputedProjections = [];
    private IReadOnlyList<SourceComputedProjection> _residualComputedProjections = [];
    public required SourceExecutionPlan ExecutionPlan { get; init; }

    public IReadOnlyList<SourceColumnRef> AcceptedColumns { get; init; } = [];

    public IReadOnlyList<SourceComputedProjection> AcceptedComputedProjections
    {
        get => _acceptedComputedProjections;
        init
        {
            ArgumentNullException.ThrowIfNull(value);
            _acceptedComputedProjections = value.Count == 0 ? [] : Array.AsReadOnly(value.ToArray());
        }
    }

    public IReadOnlyList<SourceComputedProjection> ResidualComputedProjections
    {
        get => _residualComputedProjections;
        init
        {
            ArgumentNullException.ThrowIfNull(value);
            _residualComputedProjections = value.Count == 0 ? [] : Array.AsReadOnly(value.ToArray());
        }
    }

    public RowStreamReplayability Replayability { get; init; } = RowStreamReplayability.Unknown;

    /// <summary>
    /// Optional provider permission to replace repeated source calls by one complete enumeration
    /// on first demand within an execution. Requires replayable or materialized rows. Equal nonempty
    /// keys on the same schema and method must identify equivalent rows across aliases and settings.
    /// Opening, reading additional rows and omitting subsequent calls must have no observable effects,
    /// including warnings, failures or volatile values. Leave unset unless all these conditions hold.
    /// For numeric quantified comparisons Core can also summarize scans with fixed integral
    /// literals. The provider must still grant permission and account for the arguments in its key.
    /// Outer-row references and runtime parameters do not qualify as fixed literals.
    /// </summary>
    public string? EnumerationReuseKey { get; init; }

    /// <summary>
    /// Optional exact Int32 or nullable Int32 column for a completed inner join filter.
    /// Grant only for a fresh <see cref="IInt32ProbeFilterSource"/> per execution when
    /// discarding misses before decoding cannot affect errors, warnings, slicing or side effects.
    /// The source can decline each offer. No runtime membership is stored in this plan.
    /// </summary>
    public string? Int32ProbeFilterColumn { get; init; }

    public SourcePredicateExpression? AcceptedPredicate { get; init; }

    public SourcePredicateExpression? ResidualPredicate { get; init; }

    /// <summary>
    /// A stable, global ordering of all returned chunks. This promise applies to every execution
    /// of this plan, independently of pushdown. Use Core comparison semantics, including nulls
    /// first for ascending keys and last for descending keys. Equal keys retain encounter order.
    /// Leave empty when the provider cannot guarantee the order across the entire stream.
    /// </summary>
    public IReadOnlyList<OrderByExpression> GuaranteedOrder
    {
        get => _guaranteedOrder;
        init
        {
            ArgumentNullException.ThrowIfNull(value);
            _guaranteedOrder = value.Count == 0 ? [] : Array.AsReadOnly(value.ToArray());
        }
    }

    private readonly IReadOnlyList<OrderByExpression> _guaranteedOrder = [];

    /// <summary>
    /// Every full key in GuaranteedOrder identifies at most one row across all chunks,
    /// including keys containing nulls. Enables incremental positional window evaluation
    /// and early source disposal. Never infer this promise from a sorted sample.
    /// </summary>
    public bool GuaranteedOrderIsUnique { get; init; }

    public IReadOnlyList<OrderByExpression> AcceptedOrderBy { get; init; } = [];

    public IReadOnlyList<OrderByExpression> ResidualOrderBy { get; init; } = [];

    public long? AcceptedSkip { get; init; }

    public long? ResidualSkip { get; init; }

    public long? AcceptedTake { get; init; }

    public long? ResidualTake { get; init; }

    public CardinalityEstimate? Cardinality { get; init; }

    /// <summary>Optional post-pushdown key statistics. Supply only when either input may be read first.</summary>
    public SourceKeyStatistics? KeyStatistics { get; init; }

    public IReadOnlyList<OptimizationDiagnostic> Diagnostics { get; init; } = [];

    /// <summary>Provider-authored public warnings or recognized errors.</summary>
    public IReadOnlyList<Musoq.Schema.Diagnostics.DataSourceDiagnostic> ReportedDiagnostics
    {
        get => _reportedDiagnostics;
        init
        {
            ArgumentNullException.ThrowIfNull(value);
            _reportedDiagnostics = Array.AsReadOnly(System.Linq.Enumerable.ToArray(value));
        }
    }

    private readonly IReadOnlyList<Musoq.Schema.Diagnostics.DataSourceDiagnostic> _reportedDiagnostics = [];

    public IReadOnlyList<SourceContractDiagnostic> ContractDiagnostics { get; init; } = [];

    public static SourcePlanResult RejectAll(SourcePlanRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return new SourcePlanResult
        {
            ExecutionPlan = SourceExecutionPlan.Empty(request.Identity) with { Replayability = request.Replayability },
            ResidualPredicate = request.Predicate,
            ResidualComputedProjections = request.RequestedComputedProjections,
            ResidualOrderBy = request.OrderBy,
            ResidualSkip = request.Skip,
            ResidualTake = request.Take,
            Replayability = request.Replayability,
            Cardinality = CardinalityEstimate.Unknown("Source did not accept ORDER BY/SKIP/TAKE pushdown."),
        };
    }

    public static SourcePlanResult AcceptAll(SourcePlanRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return new SourcePlanResult
        {
            ExecutionPlan = new SourceExecutionPlan
            {
                Identity = request.Identity,
                AcceptedColumns = request.RequiredColumns,
                AcceptedComputedProjections = request.RequestedComputedProjections,
                Replayability = request.Replayability,
                AcceptedPredicate = request.Predicate,
                PredicateApplications = SourcePredicateApplication.ForRowFiltering(request.Predicate),
                AcceptedOrderBy = request.OrderBy,
                AcceptedSkip = request.Skip,
                AcceptedTake = request.Take,
            },
            AcceptedColumns = request.RequiredColumns,
            AcceptedComputedProjections = request.RequestedComputedProjections,
            AcceptedPredicate = request.Predicate,
            AcceptedOrderBy = request.OrderBy,
            AcceptedSkip = request.Skip,
            AcceptedTake = request.Take,
            Replayability = request.Replayability,
        };
    }
}
