using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Architecture;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class GeneratedCodePerformanceBaselineInventoryTests
{
    private static readonly string[] ForbiddenGeneratedExecutionTokens =
    [
        "GetNestedValue",
        "GetNestedValueAccessor",
        "GetRequiredType",
        "GetRowSourceChunks",
        "System.Reflection",
    ];

    [TestMethod]
    public void CurrentCorpus_ContainsExpectedSnapshotsAndNoGeneratedReflection()
    {
        var files = global::Musoq
            .Tests.Common.RequiredSourceInventory.Files(GeneratedCodeSampleArtifacts.SamplesDirectory, "*.cs")
            .ToArray();

        Assert.AreEqual(GeneratedCodeSamplesCatalog.ExpectedSampleCount, files.Length);
        Assert.AreEqual(GeneratedCodeSamplesCatalog.ExpectedSampleCount, GeneratedCodeSamplesCatalog.Samples.Count);

        var expectedFiles = new[]
        {
            "K01_LibraryMixedNumericGroups.cs",
            "K02_LibraryCustomMultiArgumentGroups.cs",
            "K03_LibraryRunningWindow.cs",
            "K04_LibraryCompositeNullableGroups.cs",
            "K05_LibraryGroupedWindowPipeline.cs",
            "Q122_ScriptParameterSourceArgument.cs",
            "Q132_ScriptVariableSourceArgument.cs",
            "Q227_PerformanceJoinAggregate.cs",
            "Q228_PerformanceWideCorrelatedSubquery.cs",
            "Q229_PerformanceWindowCteSetOperation.cs",
            "Q230_PerformanceTableProjection.cs",
            "Q231_PublicDynamicRootConstant.cs",
            "Q232_PublicDynamicRootFilterProjection.cs",
            "Q233_PublicDynamicNestedNullable.cs",
            "Q234_PublicDynamicJoinMethod.cs",
            "Q236_QueryRowDeclaredEntity.cs",
            "Q237_QueryRowReadonlyStruct.cs",
            "Q238_QueryRowSealedClass.cs",
            "Q239_QueryRowZeroField.cs",
            "Q240_QueryRowSpecialNames.cs",
            "Q241_QueryRowLifetimeBoundary.cs",
            "Q248_LoopInvariantStableApplyProjection.cs",
            "Q249_LoopInvariantVolatileApplyProjection.cs",
            "Q250_LoopInvariantStableAndVolatileFunctions.cs",
            "Q251_LoopInvariantEmptyApply.cs",
            "Q252_StableFilterProjectionReuse.cs",
            "Q253_VolatileFilterProjectionReuse.cs",
            "Q254_SharedStableWindowInputs.cs",
            "Q255_VolatileWindowInputs.cs",
            "Q256_ParallelAggregateSharedArguments.cs",
            "Q257_PivotPredicateDispatch.cs",
            "Q258_GuardedStableApplyPredicate.cs",
            "Q259_GuardedVolatileOuterApplyPredicate.cs",
            "Q260_StableAsOfProbeKeys.cs",
            "Q261_StableRangeJoinKeys.cs",
            "Q262_CorrelatedCteProbeReuse.cs",
            "Q263_StableUnpivotExpansion.cs",
            "Q264_BoundaryRowShapeNarrowing.cs",
            "Q265_SourceComputedProjectionAccepted.cs",
            "Q266_SourceComputedProjectionResidual.cs",
            "Q267_RecursiveStableScalarInvariant.cs",
            "Q324_EnumQueryScopedRows.cs",
            "Q58_BinaryGenericInterpret.cs",
            "Q59_BinaryNestedGenericInterpret.cs",
        };

        var actualFiles = files.Select(Path.GetFileName).ToArray();
        CollectionAssert.IsSubsetOf(expectedFiles, actualFiles);

        var benchmarkFiles = global::Musoq.Tests.Common.RequiredSourceInventory.Files(
            BenchmarkSnapshotGenerator.DirectoryPath,
            "*.cs"
        );
        var offenders = FindTokenOffenders(files.Concat(benchmarkFiles), ForbiddenGeneratedExecutionTokens);
        Assert.IsEmpty(offenders, FormatOffenders(offenders));

        var rendererDirectory = Path.Combine(
            RepositoryRoot(),
            "src",
            "dotnet",
            "Musoq.Targets.CSharpClr",
            "Rendering",
            "Execution"
        );
        var rendererFiles = global::Musoq.Tests.Common.RequiredSourceInventory.Files(
            rendererDirectory,
            "*.cs",
            SearchOption.AllDirectories
        );
        var rendererOffenders = FindTokenOffenders(rendererFiles, ForbiddenGeneratedExecutionTokens[..^1]);
        Assert.IsEmpty(rendererOffenders, FormatOffenders(rendererOffenders));
    }

    [TestMethod]
    public void Q228_WideCorrelation_UsesNestedTypedTupleKeys()
    {
        var source = File.ReadAllText(
            Path.Combine(GeneratedCodeSampleArtifacts.SamplesDirectory, "Q228_PerformanceWideCorrelatedSubquery.cs")
        );

        Assert.IsFalse(source.Contains("CreateNullableHashJoinKey", StringComparison.Ordinal));
        Assert.Contains("ValueTuple<", source);
        Assert.Contains("ValueTuple<int?>", source);
    }

    [TestMethod]
    public void Q229_WindowSet_UsesTypedGlobalSortCarrierAndTypedCteRows()
    {
        var source = File.ReadAllText(
            Path.Combine(GeneratedCodeSampleArtifacts.SamplesDirectory, "Q229_PerformanceWindowCteSetOperation.cs")
        );

        Assert.Contains("private sealed class LeftShape0", source);
        Assert.IsFalse(source.Contains("ResultShape0", StringComparison.Ordinal));
        Assert.IsFalse(source.Contains("RightRow0", StringComparison.Ordinal));
        Assert.Contains("MaterializeGeneratedRows<Cte0Row0>", source);
        Assert.Contains("yield return new LeftRow0(__musoqShapeRow", source);
        Assert.IsFalse(source.Contains("new List<LeftRow0>()", StringComparison.Ordinal));
        Assert.Contains("resultSortedRows = result.OrderBy", source);
        Assert.Contains("yield return resultSortedRowsRow", source);
        Assert.Contains("MaterializeChunkedRowsList", source);
        Assert.Contains("CompleteResult [resultSorted: LeftRow0 <- LeftShape0]", source);
    }

    [TestMethod]
    public void Q230_TableProjection_ProjectsFinalRowsDirectly()
    {
        var source = File.ReadAllText(
            Path.Combine(GeneratedCodeSampleArtifacts.SamplesDirectory, "Q230_PerformanceTableProjection.cs")
        );

        var generatedCode = source[source.IndexOf("// === Generated C# ===", StringComparison.Ordinal)..];

        Assert.Contains("return new ResultRow0(", generatedCode);
        Assert.DoesNotContain("__musoqMaterializedTable", generatedCode);
        Assert.Contains("Stream(QueryRunContext", generatedCode);
        Assert.IsFalse(generatedCode.Contains("ResultShape0", StringComparison.Ordinal));
        Assert.IsFalse(generatedCode.Contains("ComputeShapeRows", StringComparison.Ordinal));
    }

    private static Dictionary<string, string[]> FindTokenOffenders(
        IEnumerable<string> files,
        IEnumerable<string> tokens
    )
    {
        var tokenArray = tokens.ToArray();
        return files
            .Select(path => new
            {
                FileName = Path.GetRelativePath(RepositoryRoot(), path),
                Tokens = tokenArray
                    .Where(token => File.ReadAllText(path).Contains(token, StringComparison.Ordinal))
                    .ToArray(),
            })
            .Where(item => item.Tokens.Length > 0)
            .ToDictionary(item => item.FileName, item => item.Tokens, StringComparer.Ordinal);
    }

    private static string FormatOffenders(IReadOnlyDictionary<string, string[]> offenders)
    {
        return string.Join(
            Environment.NewLine,
            offenders.Select(item => $"{item.Key}: {string.Join(", ", item.Value)}")
        );
    }

    private static string RepositoryRoot() => RepositorySourceScan.RepositoryRoot();
}
