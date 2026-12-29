using System.Collections.Generic;

namespace Musoq.Targets.CSharpClr;

internal sealed class ExecutionRenderSession
{
    private static readonly TimeSpan DefaultRegexMatchTimeout = new CompilationOptions().RegexMatchTimeout;

    internal Dictionary<ExecutionConstantInSet, string> ConstantInSetFieldNames { get; } = [];
    internal List<ExecutionCSharpRenderer.ConstantInSetField> ConstantInSetFields { get; } = [];
    internal Dictionary<string, string> StaticMetadataFieldNames { get; } = new(StringComparer.Ordinal);
    internal List<ExecutionCSharpRenderer.StaticMetadataField> StaticMetadataFields { get; } = [];
    internal Dictionary<ExecutionForEach, string> PartitionOperations { get; } =
        new(ReferenceEqualityComparer.Instance);
    internal Dictionary<string, string> AggregateGroupTypeNames { get; } = new(StringComparer.Ordinal);
    internal Dictionary<ExecutionParallelFilterProjectLoop, string> ParallelFilterProjectFunctionNames { get; } = [];
    internal Dictionary<string, string> ParallelSingleKeyAggregateFunctionNames { get; } = new(StringComparer.Ordinal);
    internal ExecutionPlanOperatorCatalog OperatorCatalog { get; set; } =
        ExecutionPlanOperatorCatalog.Create(string.Empty);
    internal bool ProfileRecorderInScope { get; set; }
    internal bool IsSubqueryHelper { get; set; }
    internal IReadOnlyDictionary<int, string> StoredRowsCacheNames { get; set; } = new Dictionary<int, string>();
    internal Dictionary<int, string> DeclaredStoredRowsCaches { get; set; } = [];
    internal int StoredRowsCacheScope { get; set; }
    internal int StoredRowsCacheScopeCount { get; set; }
    internal ExecutionResultStream? ResultStream { get; set; }
    internal HashSet<string> RenumberedRowTypes { get; } = new(StringComparer.Ordinal);

    internal IReadOnlyDictionary<string, GeneratedRowShape> TableRowShapesByVariableName { get; set; } =
        new Dictionary<string, GeneratedRowShape>(StringComparer.Ordinal);
    internal IReadOnlyDictionary<string, HashSet<string>> GeneratedRowVariableTypeNamesByName { get; set; } =
        new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
    internal IReadOnlyDictionary<int, TypedStoredTableResult> TypedStoredTableResults { get; set; } =
        new Dictionary<int, TypedStoredTableResult>();
    internal IReadOnlyDictionary<string, TypedStoredTableResult> ColumnarStoredTableResultsByTableName { get; set; } =
        new Dictionary<string, TypedStoredTableResult>(StringComparer.Ordinal);
    internal IReadOnlyDictionary<string, GeneratedRowShape> TypedRowBufferVariables { get; set; } =
        new Dictionary<string, GeneratedRowShape>(StringComparer.Ordinal);
    internal IReadOnlyDictionary<
        ExecutionBlock,
        ExecutionCSharpRenderer.SingleKeyAggregateUpdateHelper
    > SingleKeyAggregateUpdateHelpersByBlock { get; set; } =
        new Dictionary<ExecutionBlock, ExecutionCSharpRenderer.SingleKeyAggregateUpdateHelper>();
    internal IReadOnlyDictionary<
        ExecutionBlock,
        ExecutionCSharpRenderer.EnumerableTraversalHelper
    > EnumerableTraversalHelpersByBlock { get; set; } =
        new Dictionary<ExecutionBlock, ExecutionCSharpRenderer.EnumerableTraversalHelper>();
    internal HashSet<ExecutionBlock> SuppressedEnumerableTraversalHelperBlocks { get; } = [];
    internal IReadOnlyDictionary<
        string,
        IReadOnlySet<ExecutionCSharpRenderer.GeneratedRowContextConstructor>
    > GeneratedRowConstructorUsagesByType { get; set; } =
        new Dictionary<string, IReadOnlySet<ExecutionCSharpRenderer.GeneratedRowContextConstructor>>(
            StringComparer.Ordinal
        );
    internal IReadOnlySet<string> GeneratedRowTypesUsedAsRowContexts { get; set; } =
        new HashSet<string>(StringComparer.Ordinal);
    internal IReadOnlySet<string> GeneratedRowTypesUsedAtPublicBoundary { get; set; } =
        new HashSet<string>(StringComparer.Ordinal);
    internal IReadOnlySet<string> GeneratedRowTypesRequiringRowBase { get; set; } =
        new HashSet<string>(StringComparer.Ordinal);
    internal Dictionary<int, int> StoredGeneratedRowsLoopNameCounts { get; set; } = [];
    internal int ChunkedLoopBreakTargetCount { get; set; }
    internal int EnumIntrinsicPatternCount { get; set; }
    internal int StringMatchPatternCount { get; set; }
    internal int StringPredicateCaptureCount { get; set; }
    internal ExecutionBlock? ValueCaptureScope { get; set; }
    internal HashSet<string>? ValueCaptureNames { get; set; }
    internal Musoq.Evaluator.Visitors.StringConcatenationCodeEmitter StringConcatenation { get; } =
        new("__MusoqQueryConcat");
    internal bool IncludeCteIndexResults { get; set; }
    internal bool IncludeCteRowResults { get; set; }
    internal bool IncludeTableResults { get; set; } = true;
    internal TimeSpan RegexMatchTimeout { get; set; } = DefaultRegexMatchTimeout;
    internal bool UseQueryRunContext { get; set; }
    internal bool UsesTolerantInterpretation { get; init; }
    internal string QueryIdentifier { get; set; } = "compiled";
    internal bool EmitChunkLoopCancellationChecks { get; set; } = true;
    internal bool SkipInitialLoopCancellationCheck { get; set; }
    internal string? RecursiveCteCancellationCounterName { get; set; }
    internal bool SuppressSingleKeyAggregateUpdateHelpers { get; set; }
    internal bool ReuseStoredRows { get; set; }
    internal IReadOnlyDictionary<string, string> DirectSortedRowBufferSources { get; set; } =
        new Dictionary<string, string>(StringComparer.Ordinal);
    internal FinalShapeYieldSink? FinalShapeYieldSink { get; set; }
    internal TypedOutputBinding? FinalTypedOutput { get; set; }
}
