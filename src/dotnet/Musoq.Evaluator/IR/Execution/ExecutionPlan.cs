using System.Collections.Generic;
using System.Linq;
using Musoq.Targets.Abstractions;

namespace Musoq.Evaluator.IR.Execution;

public sealed record ExecutionPlan
{
    public ExecutionPlan(
        string identifier,
        IReadOnlyList<RowShape> shapes,
        ExecutionBlock body,
        FinalShapeResult? finalResult = null,
        ExecutionSemanticsContract? semanticsContract = null,
        int executionIrVersion = TargetContractVersions.ExecutionIr,
        IEnumerable<ExecutionStoredTableRepresentationPlan>? storedTableRepresentations = null
    )
    {
        if (executionIrVersion <= 0)
            throw new ArgumentOutOfRangeException(nameof(executionIrVersion));

        Identifier = identifier;
        Shapes = shapes;
        Body = body;
        FinalResult = finalResult;
        SemanticsContract = semanticsContract ?? ExecutionSemanticsContract.Current;
        ExecutionIrVersion = executionIrVersion;
        StoredTableRepresentations = storedTableRepresentations?.ToArray() ?? [];
    }

    public string Identifier { get; init; }

    private IReadOnlyList<RowShape> _shapes = [];

    public IReadOnlyList<RowShape> Shapes
    {
        get => _shapes;
        init => _shapes = ExecutionIrCollections.Freeze(value);
    }

    private TimeSpan _regexMatchTimeout = Musoq.Runtime.RuntimeCacheOptions.DefaultRegexTimeout;

    /// <summary>Gets the finite per-match pattern budget selected before target rendering.</summary>
    public TimeSpan RegexMatchTimeout
    {
        get => _regexMatchTimeout;
        init => _regexMatchTimeout = Musoq.Runtime.RegexMatchTimeoutPolicy.Validate(value);
    }

    public ExecutionBlock Body { get; init; }
    private IReadOnlyList<ExecutionStructuralCarrier> _structuralCarriers = [];
    public IReadOnlyList<ExecutionStructuralCarrier> StructuralCarriers
    {
        get => _structuralCarriers;
        init => _structuralCarriers = ExecutionIrCollections.Freeze(value);
    }

    internal IReadOnlyList<string> NonNullMembershipParameters { get; init; } = [];

    public FinalShapeResult? FinalResult { get; init; }

    /// <summary>The executable result boundary after planning, absent for metadata-only statements.</summary>
    public ExecutionResultStream? ResultStream =>
        CodeGeneration.StreamResultInfoResolver.TryResolveRenderPlan(this, out var output)
            ? output.FinalSinkPlans.StreamOutput.Stream
            : null;

    public ExecutionSemanticsContract SemanticsContract { get; init; }

    public int ExecutionIrVersion { get; init; }

    private IReadOnlyList<ExecutionStoredTableRepresentationPlan> _storedTableRepresentations = [];

    /// <summary>
    /// Gets the immutable storage decisions selected by the planner for each
    /// stored CTE table. Targets consume this map without rediscovering it.
    /// </summary>
    public IReadOnlyList<ExecutionStoredTableRepresentationPlan> StoredTableRepresentations
    {
        get => _storedTableRepresentations;
        init
        {
            ArgumentNullException.ThrowIfNull(value);
            var frozen = ExecutionIrCollections.Freeze(value);
            if (frozen.Select(static representation => representation.TableIndex).Distinct().Count() != frozen.Count)
                throw new ArgumentException("Stored table representation indexes must be unique.", nameof(value));

            _storedTableRepresentations = frozen;
        }
    }
}
