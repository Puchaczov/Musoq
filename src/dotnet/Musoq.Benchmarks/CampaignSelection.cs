using Musoq.Benchmarks.Scenarios;

namespace Musoq.Benchmarks;

internal sealed record AffectedSelection(
    string SuiteVersion,
    string[] CaseIds,
    SortedDictionary<string, List<string>> Reasons,
    string[] ReviewPaths,
    BenchmarkSnapshotDiff SnapshotDiff
);

internal static class CampaignSelection
{
    internal static string[] Quick() =>
        [
            .. Enumerable
                .Range(1, 10)
                .Select(index =>
                    ScenarioCatalog.All.Single(s => s.Id.StartsWith($"X{index:00}_", StringComparison.Ordinal)).Id
                    + "-execution-Stream-Large"
                ),
            "B01_Scan-execution-Stream-Large",
            "B14_Group-execution-Typed-Large",
            "BQ_Filter1-first-row-Stream-Large",
            "B01_Scan-compilation-warm-Stream-ContractFixture",
        ];

    internal static string[] Load(string path)
    {
        var selection = ArtifactJson.Read<AffectedSelection>(path);
        if (selection.SuiteVersion != ScenarioCatalog.SuiteVersion || selection.CaseIds is not { Length: > 0 })
            throw new ArgumentException("Empty or incompatible affected selection.");
        if (selection.ReviewPaths is { Length: > 0 })
            Console.Error.WriteLine("Review unmapped changes: " + string.Join(", ", selection.ReviewPaths));
        return selection.CaseIds;
    }

    internal static IEnumerable<CampaignCase> Resolve(
        CampaignCase[] complete,
        CampaignOptions options,
        CaseCatalogSnapshot catalog
    )
    {
        if (options.SelectedIds is not { } ids)
            return complete;
        var selected = ids.ToHashSet(StringComparer.Ordinal);
        var matches = complete.Where(c => selected.Contains(c.Definition.Id)).ToArray();
        if (matches.Length == 0 || matches.Length != ids.Length || ids.Any(id => catalog.Retirement(id) != null))
            throw new ArgumentException("Selection contains duplicate, missing or unknown cases.");
        return matches;
    }

    internal static AffectedSelection Affected(string[] args)
    {
        if (args.Length % 2 != 0)
            throw new ArgumentException("Expected option and value pairs.");
        var values = args.Chunk(2).ToDictionary(a => a[0], a => a[1]);
        if (
            !values.ContainsKey("--baseline-ref")
            || values.Keys.Any(k => k is not ("--baseline-ref" or "--candidate-patch" or "--additional-case-ids"))
        )
            throw new ArgumentException(
                "Affected requires --baseline-ref and optionally --candidate-patch and --additional-case-ids."
            );
        var root = ProvenanceCollector.RepositoryRoot();
        var diff = BenchmarkSnapshotChanges.Inspect(
            root,
            values["--baseline-ref"],
            values.GetValueOrDefault("--candidate-patch")
        );
        var paths = BenchmarkSnapshotChanges.ChangedPaths(
            root,
            diff.BaselineCommit,
            ["src/dotnet", "Directory.Build.props", "Directory.Packages.props", "global.json"]
        );
        var extra = values
            .GetValueOrDefault("--additional-case-ids", "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var cases = CampaignCases.Create(new(), Path.GetTempPath()).Select(c => c.Definition).ToArray();
        return Select(diff, cases, paths, extra);
    }

    internal static AffectedSelection Select(
        BenchmarkSnapshotDiff diff,
        CaseDefinition[] cases,
        string[] paths,
        string[] extra
    )
    {
        var reasons = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
        var review = new SortedSet<string>(StringComparer.Ordinal);
        var active = cases.Select(c => c.Id).ToHashSet(StringComparer.Ordinal);
        void Add(string id, string reason)
        {
            if (!active.Contains(id))
                throw new ArgumentException($"Unknown or retired case {id}.");
            if (!reasons.ContainsKey(id))
                reasons[id] = [];
            reasons[id].Add(reason);
        }
        foreach (var change in diff.Cases.Where(c => c.Status != "retired"))
            Add(change.CaseId, change.Status);
        foreach (var id in extra)
            Add(id, "explicit");
        if (!diff.BaselineHasSnapshots)
            review.Add("Baseline has no snapshots");
        foreach (
            var path in paths.Where(p =>
                !p.StartsWith(BenchmarkSnapshotManifest.RelativeDirectory + "/", StringComparison.Ordinal)
            )
        )
        {
            var matches = cases.Where(c => Covers(path, c)).ToArray();
            if (matches.Length == 0)
                review.Add(path);
            foreach (var item in matches)
                Add(item.Id, path);
        }
        return new(diff.SuiteVersion, reasons.Keys.ToArray(), reasons, review.ToArray(), diff);
    }

    internal static bool Covers(string path, CaseDefinition c)
    {
        if (
            path.StartsWith("src/dotnet/Musoq.Converter/", StringComparison.Ordinal)
            || path.StartsWith("src/dotnet/Musoq.Evaluator/", StringComparison.Ordinal)
            || path.StartsWith("src/dotnet/Musoq.Parser/", StringComparison.Ordinal)
            || path.StartsWith("src/dotnet/Musoq.Targets.", StringComparison.Ordinal)
        )
            return c.Phase is "compilation-cold" or "compilation-warm" or "artifact-load";
        if (
            path
            is "src/dotnet/Musoq.Schema/DataSources/IExactCountSource.cs"
                or "src/dotnet/Musoq.Schema/DataSources/DataSourceLifecycle.cs"
                or "src/dotnet/Musoq.Schema/Optimization/SourceExecutionPermissions.cs"
                or "src/dotnet/Musoq.Benchmarks.Scenarios/SearchEventScenarios.cs"
        )
            return c.ScenarioId.StartsWith("B35_Search", StringComparison.Ordinal);
        if (path.StartsWith("src/dotnet/Musoq.Schema/Interpreters/Bytes", StringComparison.Ordinal))
            return c.Sql.Contains("binary ", StringComparison.OrdinalIgnoreCase);
        if (
            path.StartsWith("src/dotnet/Musoq.Schema/Interpreters/Text", StringComparison.Ordinal)
            || path == "src/dotnet/Musoq.Schema/Interpreters/PreparedTextPattern.cs"
            || path.EndsWith("/TolerantInterpretation.cs", StringComparison.Ordinal)
        )
            return c.Sql.Contains("text ", StringComparison.OrdinalIgnoreCase)
                || c.Sql.Contains("TryInterpret<", StringComparison.OrdinalIgnoreCase);
        if (!path.StartsWith("src/dotnet/Musoq.Runtime/", StringComparison.Ordinal))
            return false;
        var name = Path.GetFileNameWithoutExtension(path);
        var helper = name.Split('.')[0];
        var family = c.ScenarioId.Split('_')[0];
        if (
            helper
            is "CompiledTypedQuery"
                or "TypedProjectionRows"
                or "TypedPostOperationRows"
                or "TypedRowOrderKey"
                or "TypedRunState"
        )
            return c.ResultApi == "Typed";
        if (c.Phase is not ("execution" or "first-row" or "first-100"))
            return false;
        return helper switch
        {
            "AsOfJoinIndex" or "AsOfTieBreakComparerFactory" => family is "B09" or "X04",
            "HashJoinBucket"
            or "IndexedHashJoinRow"
            or "NativeEqualityKey"
            or "PairedRangeIndex"
            or "PartitionedRangeIndex" => Join(family),
            "FrameBound"
            or "FrameBoundKind"
            or "RangeFrameResolver"
            or "WindowFunctionHelpers"
            or "WindowIntOrderBuilder"
            or "WindowPartitionBuilder"
            or "WindowPartitionCountBuilder"
            or "WindowPartitionCountResult"
            or "WindowPartitionSet" => family is "B15" or "B16" or "B17" or "X01" or "X02" or "X04" or "X07" or "X10",
            "IntervalOperations" or "IntervalValues" => family is "B33" or "B34",
            "DenseGroupMap" => family is "B11" or "B14" or "B18" or "B34" || family.StartsWith('X'),
            "TableRowOrdering" or "RowOrderingComparison" or "RowOrderKey" => Ordering(c),
            "EvaluationHelper" => name switch
            {
                "EvaluationHelper.JoinHelpers" or "EvaluationHelper.RangeJoinIndex" => Join(family),
                "EvaluationHelper.BoundedTopRecordList"
                or "EvaluationHelper.SmallBoundedTopRecordList"
                or "EvaluationHelper.TableRows.TopOffset"
                or "EvaluationHelper.TableRows.TopOffsetTypes" => Ordering(c),
                "EvaluationHelper.SourceRows" or "EvaluationHelper.ParallelRows" or "EvaluationHelper.TableRows" =>
                    true,
                _ => false,
            },
            "CompiledQuery"
            or "QueryResult"
            or "IQueryResult"
            or "QueryRowsEnumerator"
            or "IQueryRows"
            or "TypedParameterValues" => true,
            _ => false,
        };
    }

    private static bool Join(string family) =>
        family is "B07" or "B08" or "B09" or "B10" or "B12" or "B33" or "B34" || family.StartsWith('X');

    private static bool Ordering(CaseDefinition c)
    {
        return c.Sql.Contains("order by", StringComparison.OrdinalIgnoreCase)
            || c.ScenarioId.StartsWith("B20_", StringComparison.Ordinal);
    }
}
