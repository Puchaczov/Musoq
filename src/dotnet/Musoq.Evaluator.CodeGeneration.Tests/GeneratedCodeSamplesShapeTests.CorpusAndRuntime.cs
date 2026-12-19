using System;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Runtime;

namespace Musoq.Evaluator.Tests;

public sealed partial class GeneratedCodeSamplesShapeTests
{
    [TestMethod]
    public void SampleCorpus_WhenCheckedIn_ShouldContainExpectedFileCount()
    {
        Assert.HasCount(ExpectedSampleFileCount + BenchmarkShapeFiles.Length, ReadAllSamples());
    }

    [TestMethod]
    public void SampleCorpus_WhenCheckedIn_ShouldUseTableRunnableContract()
    {
        var samples = ReadAllSamples();
        var legacyContractSamples = samples
            .Where(static sample =>
                sample.Content.Contains("BaseOperations, IRunnable, IParameterizedRunnable", StringComparison.Ordinal)
            )
            .Select(static sample => sample.FileName)
            .ToArray();
        var missingTableContractSamples = samples
            .Where(static sample =>
                !HasDeclaredResultContract(sample)
                || !sample.Content.Contains("IQueryProgressSource", StringComparison.Ordinal)
            )
            .Select(static sample => sample.FileName)
            .ToArray();

        Assert.IsEmpty(
            legacyContractSamples,
            $"Generated samples should not declare IRunnable: {string.Join(", ", legacyContractSamples)}"
        );
        Assert.IsEmpty(
            missingTableContractSamples,
            $"Generated samples should declare IRowRunnable: {string.Join(", ", missingTableContractSamples)}"
        );
    }

    [TestMethod]
    public void InClauseSamples_WhenCheckedIn_ShouldStayWithinInlineArrayAllocationBudget()
    {
        var offenders = ReadAllSamples()
            .Where(static sample => ContainsInlineArrayIndexOf(sample.Content))
            .Select(static sample => sample.FileName)
            .ToArray();

        Assert.IsLessThanOrEqualTo(
            InlineInArrayAllocationBudget,
            offenders.Length,
            $"Inline per-row IN array allocations exceeded budget. Offenders: {string.Join(", ", offenders)}"
        );
    }

    [TestMethod]
    public void LargeInClauseSample_WhenCheckedIn_ShouldUseSwitchExpression()
    {
        var sample = ReadSample(LargeInClauseSampleFileName).Content;

        Assert.Contains("SqlIn(name, membershipValue => (membershipValue switch", sample);
        Assert.Contains("\"A\" or \"B\"", sample);
        Assert.IsFalse(sample.Contains("__inSet_", StringComparison.Ordinal));
        Assert.IsFalse(sample.Contains(HashSetPattern, StringComparison.Ordinal));
        Assert.IsFalse(ContainsInlineArrayIndexOf(sample));
    }

    [TestMethod]
    public void LargeInClauseSample_WhenCheckedIn_ShouldUseStaticColumnMetadata()
    {
        var sample = ReadSample(LargeInClauseSampleFileName).Content;

        Assert.Contains(StaticColumnMetadataPattern, sample);
        Assert.Contains(StaticSchemaMetadataPattern, sample);
        Assert.IsFalse(sample.Contains("var ko3ikoInferredInfoTable = new ISchemaColumn[]", StringComparison.Ordinal));
        Assert.IsFalse(sample.Contains("new Table(\"result\", new Column[]", StringComparison.Ordinal));
    }

    [TestMethod]
    public void SerialOutputSamples_WhenCheckedIn_ShouldUseShapeStreamAndCapacityHints()
    {
        var samples = ReadNamedSamples("Q01_SimpleSelectWhere.cs", "Q07_GroupByHavingOrderBy.cs")
            .ToDictionary(static sample => sample.FileName);
        var simpleSelect = samples["Q01_SimpleSelectWhere.cs"].Content;
        var groupedSort = samples["Q07_GroupByHavingOrderBy.cs"].Content;

        Assert.Contains(
            "private IEnumerable<ResultRow0> ComputeRows_compiled_0(QueryRunContext queryContext)",
            simpleSelect
        );
        Assert.Contains("return ComputeRows_compiled_0(queryContext);", simpleSelect);
        Assert.Contains("ScriptParameterBinder.ValidateNoParameters(queryContext.TypedParameters);", simpleSelect);
        Assert.DoesNotContain("ExecutionState.Capture(", simpleSelect);
        Assert.DoesNotContain("QueryProgressEventHandler OnQueryProgress =", simpleSelect);
        Assert.DoesNotContain("public override void AssignValue", simpleSelect);
        Assert.DoesNotContain("public override bool HasColumn", simpleSelect);
        Assert.Contains("public string Name { get; }", simpleSelect);
        Assert.Contains("yield return new ResultRow0(ko3iko.Name, population);", simpleSelect);
        Assert.DoesNotContain("TableProjectionRows.", simpleSelect);
        Assert.DoesNotContain("new QueryEnumerable<", simpleSelect);
        Assert.DoesNotContain("private Table ComputeTable_compiled_0(", simpleSelect);
        Assert.Contains("result.Add(new ResultShape0(", groupedSort);
        Assert.Contains(EnsureCapacityPattern, groupedSort);
    }

    [TestMethod]
    public void SourceScans_WhenCheckedIn_ShouldSplitDirectRowSourceRows()
    {
        var samples = ReadNamedSamples("Q01_SimpleSelectWhere.cs", InnerJoinSampleFileName)
            .ToDictionary(static sample => sample.FileName);
        var inlineRowSourceReads = samples
            .Values.SelectMany(static sample =>
                sample
                    .Content.Split(["\r\n", "\n"], StringSplitOptions.None)
                    .Where(static line =>
                        line.Contains(".SourceInvocation<", StringComparison.Ordinal)
                        && line.Contains(").Chunks;", StringComparison.Ordinal)
                    )
                    .Select(line => $"{sample.FileName}: {line.Trim()}")
            )
            .ToArray();

        Assert.IsEmpty(
            inlineRowSourceReads,
            $"Direct source scans should split SourceInvocation<T>() from .Chunks: {string.Join(Environment.NewLine, inlineRowSourceReads)}"
        );

        var simpleSelect = samples["Q01_SimpleSelectWhere.cs"].Content;
        Assert.Contains("var ko3ikoRowsSource = SourceInvocation<", simpleSelect);
        Assert.Contains("var ko3ikoRows =", simpleSelect);
        Assert.Contains("ko3ikoRowsSource.Chunks", simpleSelect);

        var innerJoin = samples["Q03_InnerJoin.cs"].Content;
        Assert.Contains("var aRowsSource = SourceInvocation<", innerJoin);
        Assert.Contains("var aRows =", innerJoin);
        Assert.Contains("aRowsSource.Chunks", innerJoin);
        Assert.Contains("var bRowsSource = SourceInvocation<", innerJoin);
        Assert.Contains("var bRows =", innerJoin);
        Assert.Contains("bRowsSource.Chunks", innerJoin);
    }

    [TestMethod]
    public void StreamingClassMembers_UseCallbacksFromTheRunContext()
    {
        var sample = ReadSample(InnerJoinSampleFileName).Content;

        AssertFragmentsInOrder(
            sample,
            "public event DataSourceEventHandler DataSourceProgress;",
            "public event QueryPhaseEventHandler PhaseChanged;",
            "public IEnumerable<IReadOnlyRow> Stream(QueryRunContext queryContext)",
            "private IEnumerable<ResultRow0> ComputeRows_compiled_0(",
            "private IEnumerable<ResultRow0> ComputeShapeRows_compiled_0(",
            "OnPhaseChanged = queryContext.NotifyPhaseChanged;",
            "OnDataSourceProgress = queryContext.NotifyDataSourceProgress;",
            "private sealed class ResultRow0"
        );
        Assert.DoesNotContain("private sealed class ResultShape0", sample);
        Assert.DoesNotContain("private void OnPhaseChanged", sample);
        Assert.DoesNotContain("private void OnDataSourceProgress", sample);
    }

    [TestMethod]
    public void GeneratedQueryProgressAndPhaseMarkers_WhenCheckedIn_ShouldStayOutsideRowLoops()
    {
        var generatedCode = ExtractGeneratedCodeSection(ReadSample("Q01_SimpleSelectWhere.cs").Content);

        Assert.DoesNotContain("private void CompleteQueryProgress(", generatedCode);
        Assert.DoesNotContain("private void OnQueryProgress(", generatedCode);
        Assert.DoesNotContain("Action CompleteQueryProgress", generatedCode);
        Assert.Contains("__musoqProgressContext?.CompleteQueryProgress();", generatedCode);
        Assert.Contains("__musoqProgressContext != null ? QueryProgressRuntime.WrapChunks", generatedCode);

        var beginIndex = generatedCode.IndexOf(
            "OnPhaseChanged(\"compiled\", QueryPhase.Begin);",
            StringComparison.Ordinal
        );
        var fromIndex = generatedCode.IndexOf(
            "OnPhaseChanged(\"compiled\", QueryPhase.From);",
            StringComparison.Ordinal
        );
        var sourceIndex = generatedCode.IndexOf("var __ko3ikoSchema = provider.GetSchema", StringComparison.Ordinal);
        var rowsIndex = generatedCode.IndexOf("var ko3ikoRows =", StringComparison.Ordinal);
        var whereIndex = generatedCode.IndexOf(
            "OnPhaseChanged(\"compiled\", QueryPhase.Where);",
            StringComparison.Ordinal
        );
        var selectIndex = generatedCode.IndexOf(
            "OnPhaseChanged(\"compiled\", QueryPhase.Select);",
            StringComparison.Ordinal
        );
        var projectionIndex = generatedCode.IndexOf("yield return new ResultRow0(", StringComparison.Ordinal);

        Assert.IsGreaterThanOrEqualTo(0, beginIndex);
        Assert.IsLessThan(fromIndex, beginIndex);
        Assert.IsLessThan(sourceIndex, fromIndex);
        Assert.IsLessThan(rowsIndex, sourceIndex);
        Assert.IsLessThan(whereIndex, rowsIndex);
        Assert.IsLessThan(selectIndex, whereIndex);
        Assert.IsLessThan(projectionIndex, selectIndex);
    }

    [TestMethod]
    public void ScriptParameterSamples_WhenCheckedIn_ShouldBindOnceAndUseTypedLocals()
    {
        var samples = ReadNamedSamples(
                ScriptParametersWhereSelectSampleFileName,
                ScriptParameterPrimitiveDefaultsSampleFileName,
                ScriptParameterSourceArgumentSampleFileName,
                ScriptParameterTypedComparisonSampleFileName,
                ScriptParameterNumericWideningComparisonSampleFileName
            )
            .ToDictionary(static sample => sample.FileName);
        var whereSelect = samples[ScriptParametersWhereSelectSampleFileName].Content;
        var primitiveDefaults = samples[ScriptParameterPrimitiveDefaultsSampleFileName].Content;
        var sourceArgument = samples[ScriptParameterSourceArgumentSampleFileName].Content;
        var typedComparison = samples[ScriptParameterTypedComparisonSampleFileName].Content;
        var numericWidening = samples[ScriptParameterNumericWideningComparisonSampleFileName].Content;

        Assert.Contains(
            "var paramCountry = ScriptParameterBinder.GetRequired<string>(__musoqExecutionState, \"country\");",
            whereSelect
        );
        Assert.Contains(
            "var paramMinPopulation = ScriptParameterBinder.GetOptional<int>(__musoqExecutionState, \"minPopulation\", 100);",
            whereSelect
        );
        AssertScriptParameterBinderCount(nameof(whereSelect), whereSelect, 2);
        Assert.Contains("Operators.SqlCompare<string, string>(ko3iko.Country, paramCountry", whereSelect);
        Assert.Contains("return new ResultRow0(ko3iko.Name, population, paramCountry);", whereSelect);
        Assert.DoesNotContain("new ResultShape0(", whereSelect);

        Assert.Contains(
            "var paramFlag = ScriptParameterBinder.GetOptional<bool>(__musoqExecutionState, \"flag\", true);",
            primitiveDefaults
        );
        Assert.Contains(
            "var paramCode = ScriptParameterBinder.GetOptional<char>(__musoqExecutionState, \"code\", 'x');",
            primitiveDefaults
        );
        Assert.Contains(
            "var paramLimit = ScriptParameterBinder.GetOptionalNullable<int>(__musoqExecutionState, \"limit\", default(int?));",
            primitiveDefaults
        );
        Assert.Contains(
            "var paramId = ScriptParameterBinder.GetOptional<Guid>(__musoqExecutionState, \"id\", new Guid(\"2ffcf6fa-3369-4300-946a-bb131a037985\"));",
            primitiveDefaults
        );
        Assert.Contains(
            "var paramCreated = ScriptParameterBinder.GetOptional<DateTime>(__musoqExecutionState, \"created\", new DateTime(638397614450000000L, DateTimeKind.Utc));",
            primitiveDefaults
        );
        AssertScriptParameterBinderCount(nameof(primitiveDefaults), primitiveDefaults, 5);
        Assert.Contains("new ResultRow0(paramFlag, paramCode, paramLimit, paramId, paramCreated)", primitiveDefaults);

        Assert.Contains(
            "var paramKey = ScriptParameterBinder.GetOptional<string>(__musoqExecutionState, \"key\", \"KEY_1\");",
            sourceArgument
        );
        AssertScriptParameterBinderCount(nameof(sourceArgument), sourceArgument, 1);
        Assert.Contains(
            "global::Musoq.Schema.SourceArguments.Create(paramKey, global::Musoq.Schema.SourceArguments.Empty)",
            sourceArgument
        );
        var parameterBindingIndex = sourceArgument.IndexOf("var paramKey = ", StringComparison.Ordinal);
        var sourceRowsIndex = sourceArgument.IndexOf("var __ko3ikoSchema = ", StringComparison.Ordinal);
        Assert.IsLessThan(sourceRowsIndex, parameterBindingIndex);

        Assert.Contains(
            "var paramCountry = ScriptParameterBinder.GetRequired<string>(__musoqExecutionState, \"country\");",
            typedComparison
        );
        AssertScriptParameterBinderCount(nameof(typedComparison), typedComparison, 1);
        Assert.Contains("if ((Operators.SqlCompare<string, string>(country, paramCountry", typedComparison);
        Assert.DoesNotContain("TryConvertTo", typedComparison);

        Assert.Contains(
            "var paramMinPopulation = ScriptParameterBinder.GetRequired<int>(__musoqExecutionState, \"minPopulation\");",
            numericWidening
        );
        AssertScriptParameterBinderCount(nameof(numericWidening), numericWidening, 1);
        Assert.Contains("if ((population >= paramMinPopulation))", numericWidening);
        Assert.DoesNotContain("TryConvertTo", numericWidening);
        AssertTopLevelBindingBefore(
            ScriptParameterNumericWideningComparisonSampleFileName,
            numericWidening,
            "var paramMinPopulation = ",
            "var __ko3ikoSchema = "
        );
    }

    [TestMethod]
    public void ScriptParameterHelperCaptureSamples_WhenCheckedIn_ShouldPassTypedLocalsToHelpers()
    {
        var samples = ReadNamedSamples(
                ScriptParameterGroupByHelperCaptureSampleFileName,
                ScriptParameterJoinHelperCaptureSampleFileName,
                ScriptParameterCteHelperCaptureSampleFileName,
                ScriptParameterWindowHelperCaptureSampleFileName,
                ScriptParameterParallelHelperCaptureSampleFileName
            )
            .ToDictionary(static sample => sample.FileName);
        var groupBy = samples[ScriptParameterGroupByHelperCaptureSampleFileName].Content;
        var join = samples[ScriptParameterJoinHelperCaptureSampleFileName].Content;
        var cte = samples[ScriptParameterCteHelperCaptureSampleFileName].Content;
        var window = samples[ScriptParameterWindowHelperCaptureSampleFileName].Content;
        var parallel = samples[ScriptParameterParallelHelperCaptureSampleFileName].Content;

        AssertScriptParameterBinderCount(ScriptParameterGroupByHelperCaptureSampleFileName, groupBy, 2);
        Assert.Contains("ParallelSingleKeyAggregate_0(ko3ikoRows, 24, token, paramSuffix);", groupBy);
        Assert.DoesNotContain("SerialSingleKeyAggregate", groupBy);
        Assert.Contains("CancellationToken cancellationToken, string paramSuffix)", groupBy);
        Assert.Contains("private readonly string _paramSuffix;", groupBy);
        Assert.Contains("string groupKey = (ko3iko.Country + paramSuffix);", groupBy);
        AssertTopLevelBindingBefore(
            ScriptParameterGroupByHelperCaptureSampleFileName,
            groupBy,
            "var paramSuffix = ",
            "ParallelSingleKeyAggregate_0("
        );

        AssertScriptParameterBinderCount(ScriptParameterJoinHelperCaptureSampleFileName, join, 2);
        Assert.Contains(
            "_cteRowResults.Slot0 = BuildCte0(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, _cteRowResults, paramSuffix);",
            join
        );
        Assert.Contains("CteRowResults _cteRowResults, string paramSuffix)", join);
        Assert.Contains("var __storedTable0Rows = _cteRowResults.Slot0;", join);
        Assert.Contains("Statement0Row0 ab = __storedTable0Rows[__storedTable0Index];", join);
        Assert.Contains("string key = (b.City + paramSuffix);", join);
        Assert.Contains("__resultLibraryBase0.Coalesce<string>((ab.b_Name + paramSuffix), paramFallback)", join);
        AssertTopLevelBindingBefore(
            ScriptParameterJoinHelperCaptureSampleFileName,
            join,
            "var paramSuffix = ",
            "_cteRowResults.Slot0 = BuildCte0("
        );

        AssertScriptParameterBinderCount(ScriptParameterCteHelperCaptureSampleFileName, cte, 1);
        Assert.Contains(
            "_cteRowResults.Slot0 = BuildCte0(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, _cteRowResults, _cteIndexResults, paramCountry);",
            cte
        );
        Assert.Contains("CteRowResults _cteRowResults, CteIndexResults _cteIndexResults, string paramCountry)", cte);
        Assert.Contains("if ((Operators.SqlCompare<string, string>(ko3iko.Country, paramCountry", cte);
        AssertTopLevelBindingBefore(
            ScriptParameterCteHelperCaptureSampleFileName,
            cte,
            "var paramCountry = ",
            "_cteRowResults.Slot0 = BuildCte0("
        );

        AssertScriptParameterBinderCount(ScriptParameterWindowHelperCaptureSampleFileName, window, 2);
        Assert.Contains(
            "ExtractResultRowNumbersWindowKeys(resultWindowRows, resultRowNumbersPartitionKeys, resultRowNumbersOrderKeys, paramCountry, paramLabel);",
            window
        );
        Assert.Contains(
            "yield return new ResultRow0(ko3iko.Name, (long)resultRowNumbers[windowIndex], paramLabel);",
            window
        );
        Assert.IsFalse(
            window.Contains(
                "AppendResultWindowRows(resultWindowRows, result, resultRowNumbers, paramLabel);",
                StringComparison.Ordinal
            )
        );
        Assert.Contains(
            "WindowResultRowNumbersOrderKeysKey[] resultRowNumbersOrderKeys, string paramCountry, string paramLabel)",
            window
        );
        Assert.Contains(
            "resultRowNumbersOrderKeys[windowIndex] = new WindowResultRowNumbersOrderKeysKey((ko3iko.Name + paramLabel));",
            window
        );
        AssertTopLevelBindingBefore(
            ScriptParameterWindowHelperCaptureSampleFileName,
            window,
            "var paramCountry = ",
            "ExtractResultRowNumbersWindowKeys("
        );

        AssertScriptParameterBinderCount(ScriptParameterParallelHelperCaptureSampleFileName, parallel, 2);
        Assert.Contains(ParallelFilterProjectLoopPattern, parallel);
        Assert.Contains(
            "EvaluationHelper.ProjectChunkedRowsParallel<Musoq.Evaluator.Tests.Schema.RuntimeV2.RuntimeV2RegressionEntity, ResultRow0>",
            parallel
        );
        Assert.DoesNotContain("QueryRows.FromRowShards(", parallel);
        Assert.Contains("(ko3iko) => (ko3iko.Value > paramThreshold)", parallel);
        Assert.Contains(
            "new ResultRow0(ko3iko.Name, paramLabel, (int)__resultRuntimeV2RegressionLibrary0.HeavyComputation(ko3iko.Value))",
            parallel
        );
        AssertTopLevelBindingBefore(
            ScriptParameterParallelHelperCaptureSampleFileName,
            parallel,
            "var paramThreshold = ",
            "var __musoqTableSourceRows = "
        );

        foreach (
            var sample in new[]
            {
                samples[ScriptParameterGroupByHelperCaptureSampleFileName],
                samples[ScriptParameterJoinHelperCaptureSampleFileName],
                samples[ScriptParameterCteHelperCaptureSampleFileName],
                samples[ScriptParameterWindowHelperCaptureSampleFileName],
                samples[ScriptParameterParallelHelperCaptureSampleFileName],
            }
        )
        {
            AssertStaticHelpersDoNotReadRuntimeParameters(sample.FileName, sample.Content);
            AssertRowLoopsDoNotReadRuntimeParameters(sample.FileName, sample.Content);
        }
    }

    private static void AssertFragmentsInOrder(string value, params string[] fragments)
    {
        var previousIndex = -1;

        foreach (var fragment in fragments)
        {
            var index = value.IndexOf(fragment, StringComparison.Ordinal);
            Assert.IsGreaterThanOrEqualTo(0, index, $"Missing fragment '{fragment}'.");
            Assert.IsGreaterThan(previousIndex, index, $"Fragment '{fragment}' was not in the expected order.");
            previousIndex = index;
        }
    }
}
