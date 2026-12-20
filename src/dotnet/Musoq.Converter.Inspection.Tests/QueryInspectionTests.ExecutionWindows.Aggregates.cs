using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator;

namespace Musoq.Converter.Tests;

public partial class QueryInspectionTests
{
    [TestMethod]
    [DataRow(1, false)]
    [DataRow(511, true)]
    public void DecimalRangeSumSelectsBatchOnlyForWidePeerFrames(int offset, bool batch)
    {
        var result = Inspect(
            "with c as (select 1 as Score, 1.0 as Amount from #system.dual()) "
                + $"select Sum(c.Amount) over (order by c.Score range between {offset} preceding and current row) as Total from c",
            new CompilationOptions()
        );
        Assert.Contains("[reuse peer frame]", result.ExecutionPlanText);
        Assert.AreEqual(batch, result.ExecutionPlanText.Contains("[adaptive peer batch]", StringComparison.Ordinal));
        Assert.AreEqual(
            batch,
            result.GeneratedCSharpCode.Contains("DecimalSumWindowBatch.TryEvaluate", StringComparison.Ordinal)
        );
        Assert.Contains("SumAggregateKernel<decimal>.Set", result.GeneratedCSharpCode);
    }

    [TestMethod]
    public void CompileForInspection_WhenExecutionIrRendererIsEnabledForWindowedAggregates_ShouldEmitExecutionIrWindowPlan()
    {
        var result = Inspect(
            (
                "\n"
                + "                with c as (\n"
                + "                    select 'amy' as Name, 'ops' as City, 2 as Score from #system.dual()\n"
                + "                    union all (Name, City, Score) select 'bea' as Name, 'ops' as City, 3 as Score from #system.dual()\n"
                + "                )\n"
                + "                select c.Name,\n"
                + "                       Sum(c.Score) over (partition by c.City order by c.Score) as RunningScore,\n"
                + "                       Count(c.Score) over (partition by c.City) as CityCount\n"
                + "                from c"
            ),
            new CompilationOptions()
        );

        AssertExecutionPlanDoesNotContain("ExecutionPlanUnsupported", result.ExecutionPlanText);
        Assert.Contains("ComputeSumWindowKernel[BoundedRows] [", result.ExecutionPlanText);
        Assert.Contains("ComputeCountWindowKernel[WholePartition] [", result.ExecutionPlanText);
        Assert.Contains("SumAggregateKernel<int>.Set(ref resultSums0State", result.GeneratedCSharpCode);
        Assert.Contains("ResolveRangePeerFrameEnd(resultSums0OrderKeys", result.GeneratedCSharpCode);
        Assert.Contains("CountNullableAggregateKernel<int>.Get(in resultCounts1State)", result.GeneratedCSharpCode);
        Assert.IsFalse(result.GeneratedCSharpCode.Contains(".WindowSum()", StringComparison.Ordinal));
        Assert.IsFalse(result.GeneratedCSharpCode.Contains(".WindowCount()", StringComparison.Ordinal));
        Assert.IsFalse(
            result.GeneratedCSharpCode.Contains(
                "ComputeTypedPluginWindowFunction<object, decimal>",
                StringComparison.Ordinal
            )
        );
        Assert.IsFalse(
            result.GeneratedCSharpCode.Contains(
                "ComputeTypedPluginWindowFunction<object, int>",
                StringComparison.Ordinal
            )
        );
        Assert.IsFalse(result.GeneratedCSharpCode.Contains("RunningScoreValues", StringComparison.Ordinal));
        Assert.IsFalse(result.GeneratedCSharpCode.Contains("CityCountValues", StringComparison.Ordinal));
    }

    [TestMethod]
    public void CompileForExecution_WhenExecutionIrRendererIsEnabledForWindowedAggregates_ShouldRunExecutableQuery()
    {
        var compiled = CompileForExecution(
            (
                "\n"
                + "                with c as (\n"
                + "                    select 'amy' as Name, 'ops' as City, 2 as Score from #system.dual()\n"
                + "                    union all (Name, City, Score) select 'bea' as Name, 'ops' as City, 3 as Score from #system.dual()\n"
                + "                    union all (Name, City, Score) select 'cal' as Name, 'eng' as City, 5 as Score from #system.dual()\n"
                + "                )\n"
                + "                select c.Name,\n"
                + "                       c.City,\n"
                + "                       c.Score,\n"
                + "                       Sum(c.Score) over (partition by c.City order by c.Score) as RunningScore,\n"
                + "                       Count(c.Score) over (partition by c.City) as CityCount\n"
                + "                from c\n"
                + "                order by c.City, c.Score"
            ),
            new CompilationOptions()
        );

        var table = compiled.RunTable();

        Assert.AreEqual(3, table.Count);
        Assert.AreEqual("cal", table[0].ReadValue(0));
        Assert.AreEqual("eng", table[0].ReadValue(1));
        Assert.AreEqual(5, table[0].ReadValue(2));
        Assert.AreEqual(5, table[0].ReadValue(3));
        Assert.AreEqual(1L, table[0].ReadValue(4));
        Assert.AreEqual("amy", table[1].ReadValue(0));
        Assert.AreEqual("ops", table[1].ReadValue(1));
        Assert.AreEqual(2, table[1].ReadValue(2));
        Assert.AreEqual(2, table[1].ReadValue(3));
        Assert.AreEqual(2L, table[1].ReadValue(4));
        Assert.AreEqual("bea", table[2].ReadValue(0));
        Assert.AreEqual("ops", table[2].ReadValue(1));
        Assert.AreEqual(3, table[2].ReadValue(2));
        Assert.AreEqual(5, table[2].ReadValue(3));
        Assert.AreEqual(2L, table[2].ReadValue(4));
    }

    [TestMethod]
    public void CompileForInspection_WhenExecutionIrRendererIsEnabledForRunningFramedAggregateWindow_ShouldStreamExecutionIrWindowPlan()
    {
        var result = Inspect(
            (
                "\n"
                + "                with c as (\n"
                + "                    select 'amy' as Name, 2 as Score from #system.dual()\n"
                + "                    union all (Name, Score) select 'bea' as Name, 3 as Score from #system.dual()\n"
                + "                )\n"
                + "                select c.Name,\n"
                + "                       Sum(c.Score) over (\n"
                + "                           order by c.Score\n"
                + "                           rows between unbounded preceding and current row) as RunningScore\n"
                + "                from c"
            ),
            new CompilationOptions()
        );

        AssertExecutionPlanDoesNotContain("ExecutionPlanUnsupported", result.ExecutionPlanText);
        Assert.Contains("ComputeSumWindowKernel[Running] [", result.ExecutionPlanText);
        Assert.Contains("frame rows between unbounded preceding and current row", result.ExecutionPlanText);
        Assert.Contains("SumAggregateKernel<int>.Set(ref resultSumsState", result.GeneratedCSharpCode);
        Assert.Contains("SumAggregateKernel<int>.Get(in resultSumsState)", result.GeneratedCSharpCode);
        Assert.IsFalse(result.GeneratedCSharpCode.Contains(".WindowSum()", StringComparison.Ordinal));
        Assert.IsFalse(result.GeneratedCSharpCode.Contains("resultSumsValues", StringComparison.Ordinal));
        Assert.IsFalse(
            result.GeneratedCSharpCode.Contains("ComputeFramedPluginWindowFunction", StringComparison.Ordinal)
        );
    }

    [TestMethod]
    public void CompileForInspection_WhenExecutionIrRendererIsEnabledForWholeFramedAggregateWindow_ShouldStreamExecutionIrWindowPlan()
    {
        var result = Inspect(
            (
                "\n"
                + "                with c as (\n"
                + "                    select 'amy' as Name, 2 as Score from #system.dual()\n"
                + "                    union all (Name, Score) select 'bea' as Name, 3 as Score from #system.dual()\n"
                + "                )\n"
                + "                select c.Name,\n"
                + "                       Sum(c.Score) over (\n"
                + "                           order by c.Score\n"
                + "                           rows between unbounded preceding and unbounded following) as PartitionScore\n"
                + "                from c"
            ),
            new CompilationOptions()
        );

        AssertExecutionPlanDoesNotContain("ExecutionPlanUnsupported", result.ExecutionPlanText);
        Assert.Contains("ComputeSumWindowKernel[WholePartition] [", result.ExecutionPlanText);
        Assert.Contains("frame rows between unbounded preceding and unbounded following", result.ExecutionPlanText);
        Assert.Contains("SumAggregateKernel<int>.Set(ref resultSumsState", result.GeneratedCSharpCode);
        Assert.Contains("SumAggregateKernel<int>.Get(in resultSumsState)", result.GeneratedCSharpCode);
        Assert.IsFalse(result.GeneratedCSharpCode.Contains(".WindowSum()", StringComparison.Ordinal));
        Assert.IsFalse(result.GeneratedCSharpCode.Contains("resultSumsValues", StringComparison.Ordinal));
        Assert.IsFalse(
            result.GeneratedCSharpCode.Contains("ComputeFramedPluginWindowFunction", StringComparison.Ordinal)
        );
    }

    [TestMethod]
    public void CompileForInspection_WhenExecutionIrRendererIsEnabledForFramedWindowedAggregates_ShouldEmitExecutionIrWindowPlan()
    {
        var result = Inspect(
            (
                "\n"
                + "                with c as (\n"
                + "                    select 'amy' as Name, 2 as Score from #system.dual()\n"
                + "                    union all (Name, Score) select 'bea' as Name, 3 as Score from #system.dual()\n"
                + "                )\n"
                + "                select c.Name,\n"
                + "                       Sum(c.Score) over (order by c.Score rows between 1 preceding and current row) as RollingScore\n"
                + "                from c"
            ),
            new CompilationOptions()
        );

        AssertExecutionPlanDoesNotContain("ExecutionPlanUnsupported", result.ExecutionPlanText);
        Assert.Contains("ComputeSumWindowKernel[BoundedRows] [", result.ExecutionPlanText);
        Assert.Contains("frame rows between 1 preceding and current row", result.ExecutionPlanText);
        Assert.Contains("SumAggregateKernel<int>.Get(in resultSumsState)", result.GeneratedCSharpCode);
        Assert.IsFalse(
            result.GeneratedCSharpCode.Contains("ComputeFramedPluginWindowFunction", StringComparison.Ordinal)
        );
    }

    [TestMethod]
    public void CompileForInspection_WhenExecutionIrRendererIsEnabledForMinMaxFramedAggregateWindows_ShouldEmitTypedFrameKernels()
    {
        var result = Inspect(
            (
                "\n"
                + "                with c as (\n"
                + "                    select 'amy' as Name, 3 as Score from #system.dual()\n"
                + "                    union all (Name, Score) select 'bea' as Name, 1 as Score from #system.dual()\n"
                + "                    union all (Name, Score) select 'cal' as Name, 2 as Score from #system.dual()\n"
                + "                )\n"
                + "                select c.Name,\n"
                + "                       Min(c.Score) over (order by c.Score rows between 1 preceding and 1 following) as RollingMin,\n"
                + "                       Max(c.Score) over (order by c.Score rows between 1 preceding and 1 following) as RollingMax\n"
                + "                from c"
            ),
            new CompilationOptions()
        );

        AssertExecutionPlanDoesNotContain("ExecutionPlanUnsupported", result.ExecutionPlanText);
        Assert.Contains("ComputeMinWindowKernel[BoundedRows] [", result.ExecutionPlanText);
        Assert.Contains("ComputeMaxWindowKernel[BoundedRows] [", result.ExecutionPlanText);
        Assert.Contains("MinAggregateKernel<int>.Set(ref resultMins0State", result.GeneratedCSharpCode);
        Assert.Contains("MaxAggregateKernel<int>.Set(ref resultMaxs1State", result.GeneratedCSharpCode);
        Assert.Contains(".CompareTo(", result.GeneratedCSharpCode);
        Assert.IsFalse(result.GeneratedCSharpCode.Contains(".WindowMin()", StringComparison.Ordinal));
        Assert.IsFalse(result.GeneratedCSharpCode.Contains(".WindowMax()", StringComparison.Ordinal));
        Assert.IsFalse(
            result.GeneratedCSharpCode.Contains("ComputeFramedPluginWindowFunction", StringComparison.Ordinal)
        );
        Assert.IsFalse(result.GeneratedCSharpCode.Contains("resultMins0Values", StringComparison.Ordinal));
        Assert.IsFalse(result.GeneratedCSharpCode.Contains("resultMaxs1Values", StringComparison.Ordinal));
    }

    [TestMethod]
    public void CompileForExecution_WhenExecutionIrRendererIsEnabledForFramedWindowedAggregates_ShouldRunExecutableQuery()
    {
        var compiled = CompileForExecution(
            (
                "\n"
                + "                with c as (\n"
                + "                    select 'amy' as Name, 2 as Score from #system.dual()\n"
                + "                    union all (Name, Score) select 'bea' as Name, 3 as Score from #system.dual()\n"
                + "                    union all (Name, Score) select 'cal' as Name, 4 as Score from #system.dual()\n"
                + "                )\n"
                + "                select c.Name,\n"
                + "                       c.Score,\n"
                + "                       Sum(c.Score) over (order by c.Score rows between 1 preceding and current row) as RollingScore,\n"
                + "                       Avg(c.Score) over (order by c.Score rows between current row and 1 following) as ForwardAverage\n"
                + "                from c\n"
                + "                order by c.Score"
            ),
            new CompilationOptions()
        );

        var table = compiled.RunTable();

        Assert.AreEqual(3, table.Count);
        Assert.AreEqual("amy", table[0].ReadValue(0));
        Assert.AreEqual(2, table[0].ReadValue(1));
        Assert.AreEqual(2, table[0].ReadValue(2));
        Assert.AreEqual(2.5m, table[0].ReadValue(3));
        Assert.AreEqual("bea", table[1].ReadValue(0));
        Assert.AreEqual(3, table[1].ReadValue(1));
        Assert.AreEqual(5, table[1].ReadValue(2));
        Assert.AreEqual(3.5m, table[1].ReadValue(3));
        Assert.AreEqual("cal", table[2].ReadValue(0));
        Assert.AreEqual(4, table[2].ReadValue(1));
        Assert.AreEqual(7, table[2].ReadValue(2));
        Assert.AreEqual(4m, table[2].ReadValue(3));
    }

    [TestMethod]
    public void CompileForExecution_WhenExecutionIrRendererIsEnabledForMinMaxFramedAggregateWindows_ShouldRunExecutableQuery()
    {
        var compiled = CompileForExecution(
            (
                "\n"
                + "                with c as (\n"
                + "                    select 'amy' as Name, 'x' as Bucket, 3 as Score from #system.dual()\n"
                + "                    union all (Name, Bucket, Score) select 'bea' as Name, 'x' as Bucket, 1 as Score from #system.dual()\n"
                + "                    union all (Name, Bucket, Score) select 'cal' as Name, 'y' as Bucket, 2 as Score from #system.dual()\n"
                + "                    union all (Name, Bucket, Score) select 'dan' as Name, 'y' as Bucket, 5 as Score from #system.dual()\n"
                + "                )\n"
                + "                select c.Name,\n"
                + "                       Min(c.Score) over (order by c.Bucket, c.Score desc rows between 1 preceding and current row) as RollingMin,\n"
                + "                       Max(c.Score) over (order by c.Bucket, c.Score desc rows between 1 preceding and current row) as RollingMax\n"
                + "                from c\n"
                + "                order by c.Name"
            ),
            new CompilationOptions()
        );

        var table = compiled.RunTable();

        Assert.AreEqual(4, table.Count);
        Assert.AreEqual("amy", table[0].ReadValue(0));
        Assert.AreEqual(3, table[0].ReadValue(1));
        Assert.AreEqual(3, table[0].ReadValue(2));
        Assert.AreEqual("bea", table[1].ReadValue(0));
        Assert.AreEqual(1, table[1].ReadValue(1));
        Assert.AreEqual(3, table[1].ReadValue(2));
        Assert.AreEqual("cal", table[2].ReadValue(0));
        Assert.AreEqual(2, table[2].ReadValue(1));
        Assert.AreEqual(5, table[2].ReadValue(2));
        Assert.AreEqual("dan", table[3].ReadValue(0));
        Assert.AreEqual(1, table[3].ReadValue(1));
        Assert.AreEqual(5, table[3].ReadValue(2));
    }

    [TestMethod]
    public void CompileForInspection_WhenExecutionIrRendererIsEnabledForPrecedingOnlyFramedAggregateWindow_ShouldEmitExecutionIrWindowPlan()
    {
        var result = Inspect(
            (
                "\n"
                + "                with c as (\n"
                + "                    select 'amy' as Name, 1 as Score from #system.dual()\n"
                + "                    union all (Name, Score) select 'bea' as Name, 2 as Score from #system.dual()\n"
                + "                )\n"
                + "                select c.Name,\n"
                + "                       Sum(c.Score) over (order by c.Score rows between 2 preceding and 1 preceding) as PreviousScore\n"
                + "                from c"
            ),
            new CompilationOptions()
        );

        AssertExecutionPlanDoesNotContain("ExecutionPlanUnsupported", result.ExecutionPlanText);
        Assert.Contains(
            "ComputeSumWindowKernel[BoundedRows] [resultSums <- resultWindowRows value c.Score order by c.Score ASC frame rows between 2 preceding and 1 preceding]",
            result.ExecutionPlanText
        );
        Assert.Contains("SumAggregateKernel<int>.Get(in resultSumsState)", result.GeneratedCSharpCode);
        Assert.IsFalse(
            result.GeneratedCSharpCode.Contains("ComputeFramedPluginWindowFunction", StringComparison.Ordinal)
        );
    }

    [TestMethod]
    public void CompileForExecution_WhenExecutionIrRendererIsEnabledForPrecedingOnlyFramedAggregateWindow_ShouldRunExecutableQuery()
    {
        var compiled = CompileForExecution(
            (
                "\n"
                + "                with c as (\n"
                + "                    select 'amy' as Name, 1 as Score from #system.dual()\n"
                + "                    union all (Name, Score) select 'bea' as Name, 2 as Score from #system.dual()\n"
                + "                    union all (Name, Score) select 'cal' as Name, 3 as Score from #system.dual()\n"
                + "                    union all (Name, Score) select 'dan' as Name, 4 as Score from #system.dual()\n"
                + "                )\n"
                + "                select c.Name,\n"
                + "                      c.Score,\n"
                + "                       Sum(c.Score) over (order by c.Score rows between 2 preceding and 1 preceding) as PreviousScore,\n"
                + "                       Count(c.Score) over (order by c.Score rows between 2 preceding and 1 preceding) as PreviousCount\n"
                + "                from c\n"
                + "                order by c.Score"
            ),
            new CompilationOptions()
        );

        var table = compiled.RunTable();

        Assert.AreEqual(4, table.Count);
        Assert.AreEqual("amy", table[0].ReadValue(0));
        Assert.AreEqual(1, table[0].ReadValue(1));
        Assert.IsNull(table[0].ReadValue(2));
        Assert.AreEqual(0L, table[0].ReadValue(3));
        Assert.AreEqual("bea", table[1].ReadValue(0));
        Assert.AreEqual(2, table[1].ReadValue(1));
        Assert.AreEqual(1, table[1].ReadValue(2));
        Assert.AreEqual(1L, table[1].ReadValue(3));
        Assert.AreEqual("cal", table[2].ReadValue(0));
        Assert.AreEqual(3, table[2].ReadValue(1));
        Assert.AreEqual(3, table[2].ReadValue(2));
        Assert.AreEqual(2L, table[2].ReadValue(3));
        Assert.AreEqual("dan", table[3].ReadValue(0));
        Assert.AreEqual(4, table[3].ReadValue(1));
        Assert.AreEqual(5, table[3].ReadValue(2));
        Assert.AreEqual(2L, table[3].ReadValue(3));
    }

    [TestMethod]
    public void CompileForInspection_WhenExecutionIrRendererIsEnabledForRangeFramedAggregateWindow_ShouldEmitExecutionIrWindowPlan()
    {
        var result = Inspect(
            (
                "\n"
                + "                with c as (\n"
                + "                    select 'amy' as Name, 2 as Score from #system.dual()\n"
                + "                    union all (Name, Score) select 'bea' as Name, 3 as Score from #system.dual()\n"
                + "                )\n"
                + "                select c.Name,\n"
                + "                       Sum(c.Score) over (order by c.Score range between unbounded preceding and current row) as RunningScore\n"
                + "                from c"
            ),
            new CompilationOptions()
        );

        AssertExecutionPlanDoesNotContain("ExecutionPlanUnsupported", result.ExecutionPlanText);
        Assert.Contains(
            "ComputeSumWindowKernel[BoundedRows] [resultSums <- resultWindowRows value c.Score order by c.Score ASC frame range between unbounded preceding and current row]",
            result.ExecutionPlanText
        );
        Assert.Contains("SumAggregateKernel<int>.Set(ref resultSumsState", result.GeneratedCSharpCode);
        Assert.Contains("ResolveRangePeerFrameEnd(resultSumsOrderKeys", result.GeneratedCSharpCode);
        Assert.IsFalse(result.GeneratedCSharpCode.Contains(".WindowSum()", StringComparison.Ordinal));
        Assert.IsFalse(result.GeneratedCSharpCode.Contains(".AccumulateValue(", StringComparison.Ordinal));
        Assert.IsFalse(result.GeneratedCSharpCode.Contains("resultSumsValues", StringComparison.Ordinal));
        Assert.IsFalse(
            result.GeneratedCSharpCode.Contains("ComputeFramedPluginWindowFunction", StringComparison.Ordinal)
        );
    }

    [TestMethod]
    public void CompileForExecution_WhenExecutionIrRendererIsEnabledForRangeFramedAggregateWindow_ShouldRunExecutableQuery()
    {
        var compiled = CompileForExecution(
            (
                "\n"
                + "                with c as (\n"
                + "                    select 'amy' as Name, 2 as Score from #system.dual()\n"
                + "                    union all (Name, Score) select 'bea' as Name, 3 as Score from #system.dual()\n"
                + "                    union all (Name, Score) select 'cal' as Name, 4 as Score from #system.dual()\n"
                + "                )\n"
                + "                select c.Name,\n"
                + "                       c.Score,\n"
                + "                       Sum(c.Score) over (order by c.Score range between unbounded preceding and current row) as RunningScore,\n"
                + "                       Count(c.Score) over (order by c.Score range between current row and unbounded following) as RemainingCount\n"
                + "                from c\n"
                + "                order by c.Score"
            ),
            new CompilationOptions()
        );

        var table = compiled.RunTable();

        Assert.AreEqual(3, table.Count);
        Assert.AreEqual("amy", table[0].ReadValue(0));
        Assert.AreEqual(2, table[0].ReadValue(1));
        Assert.AreEqual(2, table[0].ReadValue(2));
        Assert.AreEqual(3L, table[0].ReadValue(3));
        Assert.AreEqual("bea", table[1].ReadValue(0));
        Assert.AreEqual(3, table[1].ReadValue(1));
        Assert.AreEqual(5, table[1].ReadValue(2));
        Assert.AreEqual(2L, table[1].ReadValue(3));
        Assert.AreEqual("cal", table[2].ReadValue(0));
        Assert.AreEqual(4, table[2].ReadValue(1));
        Assert.AreEqual(9, table[2].ReadValue(2));
        Assert.AreEqual(1L, table[2].ReadValue(3));
    }
}
