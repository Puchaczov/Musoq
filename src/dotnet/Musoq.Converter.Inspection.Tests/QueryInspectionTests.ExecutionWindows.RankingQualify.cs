using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator;

namespace Musoq.Converter.Tests;

public partial class QueryInspectionTests
{
    [TestMethod]
    [DataRow("RowNumber", 1, true)]
    [DataRow("Rank", 2, false)]
    [DataRow("DenseRank", 2, false)]
    public void QualifyPreservesTiesAndSharesRunningPeerEnds(string ranking, int winnersInSecondCity, bool unique)
    {
        var sql = $"""
            with c as (
                select 'a' as City, 1 as Score from #system.dual()
                union all (City, Score) select 'a' as City, 2 as Score from #system.dual()
                union all (City, Score) select 'b' as City, 3 as Score from #system.dual()
                union all (City, Score) select 'b' as City, 3 as Score from #system.dual()
            )
            select c.City, Sum(c.Score) over (order by c.Score) as Running,
                   Count(c.Score) over (order by c.Score) as Seen
            from c
            qualify 1 = {ranking}() over (partition by c.City order by c.Score)
            order by c.City
            """;
        var plan = Inspect(sql, new CompilationOptions());
        var code = plan.GeneratedCSharpCode;
        Assert.AreEqual(unique, code.Contains(".PartitionCount);", StringComparison.Ordinal));
        Assert.Contains("PeerEnds[", code);
        Assert.AreEqual(
            1,
            code.Split("WindowFunctionHelpers.ResolveRangePeerFrameEnd(", StringSplitOptions.None).Length - 1
        );
        using var compiled = CompileForExecution(sql, new CompilationOptions());
        var table = compiled.RunTable();
        Assert.AreEqual(winnersInSecondCity + 1, table.Count);
        Assert.AreEqual(1, table[0].ReadValue(1));
        Assert.AreEqual(1L, table[0].ReadValue(2));
        for (var i = 1; i < table.Count; i++)
        {
            Assert.AreEqual("b", table[i].ReadValue(0));
            Assert.AreEqual(9, table[i].ReadValue(1));
            Assert.AreEqual(4L, table[i].ReadValue(2));
        }
    }

    [TestMethod]
    public void CompileForInspection_WhenExecutionIrRendererIsEnabledForRowNumberQualify_ShouldEmitExecutionIrWindowPlan()
    {
        var result = Inspect(
            "select d.Dummy from #system.dual() d qualify RowNumber() over (order by d.Dummy) <= 1",
            new CompilationOptions()
        );

        AssertExecutionPlanDoesNotContain("ExecutionPlanUnsupported", result.ExecutionPlanText);
        Assert.Contains(
            "ComputeRowNumberWindow [resultRowNumbers <- resultWindowRows order by d.Dummy ASC qualify <= 1]",
            result.ExecutionPlanText
        );
        Assert.Contains(
            "If [((resultRowNumbers[windowIndex] > 0) AND (resultRowNumbers[windowIndex] <= 1))]",
            result.ExecutionPlanText
        );
    }

    [TestMethod]
    public void CompileForExecution_WhenExecutionIrRendererIsEnabledForPartitionedRowNumberQualify_ShouldRunExecutableQuery()
    {
        var compiled = CompileForExecution(
            (
                "\n"
                + "                with c as (\n"
                + "                    select 'a' as City, 2 as Score from #system.dual()\n"
                + "                    union all (City, Score) select 'a' as City, 1 as Score from #system.dual()\n"
                + "                    union all (City, Score) select 'b' as City, 3 as Score from #system.dual()\n"
                + "                )\n"
                + "                select c.City, c.Score\n"
                + "                from c\n"
                + "                qualify RowNumber() over (partition by c.City order by c.Score) <= 1\n"
                + "                order by c.City"
            ),
            new CompilationOptions()
        );

        var table = compiled.RunTable();

        Assert.AreEqual(2, table.Count);
        Assert.AreEqual("a", table[0].ReadValue(0));
        Assert.AreEqual(1, table[0].ReadValue(1));
        Assert.AreEqual("b", table[1].ReadValue(0));
        Assert.AreEqual(3, table[1].ReadValue(1));
    }

    [TestMethod]
    public void CompileForInspection_WhenExecutionIrRendererIsEnabledForRankWindow_ShouldEmitExecutionIrWindowPlan()
    {
        var result = Inspect(
            "select d.Dummy, Rank() over (order by d.Dummy) as rn from #system.dual() d",
            new CompilationOptions()
        );

        AssertExecutionPlanDoesNotContain("ExecutionPlanUnsupported", result.ExecutionPlanText);
        Assert.Contains(
            "ComputeRankWindow [resultRanks <- resultWindowRows order by d.Dummy ASC]",
            result.ExecutionPlanText
        );
        Assert.Contains("var resultRanks = new long[resultWindowRows.Count];", result.GeneratedCSharpCode);
        Assert.Contains("RankKernel.Get(in resultRanksContext)", result.GeneratedCSharpCode);
        Assert.IsFalse(
            result.GeneratedCSharpCode.Contains("WindowFunctionHelpers.ComputeRank", StringComparison.Ordinal)
        );
    }

    [TestMethod]
    public void CompileForInspection_WhenExecutionIrRendererIsEnabledForSinglePartitionedIntRankWindow_ShouldUseTypedIntOrderBuilder()
    {
        var result = Inspect(
            (
                "\n"
                + "                with c as (\n"
                + "                    select 'a' as City, 2 as Score from #system.dual()\n"
                + "                    union all (City, Score) select 'a' as City, 1 as Score from #system.dual()\n"
                + "                    union all (City, Score) select 'b' as City, 3 as Score from #system.dual()\n"
                + "                )\n"
                + "                select c.City, Rank() over (partition by c.City order by c.Score desc) as Rnk\n"
                + "                from c"
            ),
            new CompilationOptions()
        );

        AssertExecutionPlanDoesNotContain("ExecutionPlanUnsupported", result.ExecutionPlanText);
        Assert.Contains(
            "ComputeRankWindow [resultRanks <- resultWindowRows partition by c.City order by c.Score DESC]",
            result.ExecutionPlanText
        );
        Assert.Contains("WindowIntOrderBuilder<string>", result.GeneratedCSharpCode);
        Assert.Contains(
            "resultRanksIntOrderBuilder.Add((string)c.GetValue<string>(0), (int)c.GetValue<int>(1), windowIndex);",
            result.GeneratedCSharpCode
        );
        Assert.Contains(
            "var resultRanksPartitions = resultRanksIntOrderBuilder.ToSortedPartitionSet(true);",
            result.GeneratedCSharpCode
        );
        Assert.Contains("RankKernel.Get(in resultRanksContext)", result.GeneratedCSharpCode);
        Assert.Contains("var resultRanksOrderKeys = resultRanksIntOrderBuilder.OrderKeys;", result.GeneratedCSharpCode);
        Assert.IsFalse(
            result.GeneratedCSharpCode.Contains("WindowFunctionHelpers.ComputeRank", StringComparison.Ordinal)
        );
    }

    [TestMethod]
    public void CompileForInspection_WhenExecutionIrRendererIsEnabledForSinglePartitionedIntDenseRankWindow_ShouldUseTypedIntOrderBuilder()
    {
        var result = Inspect(
            (
                "\n"
                + "                with c as (\n"
                + "                    select 'a' as City, 2 as Score from #system.dual()\n"
                + "                    union all (City, Score) select 'a' as City, 1 as Score from #system.dual()\n"
                + "                    union all (City, Score) select 'b' as City, 3 as Score from #system.dual()\n"
                + "                )\n"
                + "                select c.City, DenseRank() over (partition by c.City order by c.Score desc) as Rnk\n"
                + "                from c"
            ),
            new CompilationOptions()
        );

        AssertExecutionPlanDoesNotContain("ExecutionPlanUnsupported", result.ExecutionPlanText);
        Assert.Contains(
            "ComputeDenseRankWindow [resultDenseRanks <- resultWindowRows partition by c.City order by c.Score DESC]",
            result.ExecutionPlanText
        );
        Assert.Contains("WindowIntOrderBuilder<string>", result.GeneratedCSharpCode);
        Assert.Contains(
            "resultDenseRanksIntOrderBuilder.Add((string)c.GetValue<string>(0), (int)c.GetValue<int>(1), windowIndex);",
            result.GeneratedCSharpCode
        );
        Assert.Contains(
            "var resultDenseRanksPartitions = resultDenseRanksIntOrderBuilder.ToSortedPartitionSet(true);",
            result.GeneratedCSharpCode
        );
        Assert.Contains("DenseRankKernel.Get(in resultDenseRanksContext)", result.GeneratedCSharpCode);
        Assert.Contains(
            "var resultDenseRanksOrderKeys = resultDenseRanksIntOrderBuilder.OrderKeys;",
            result.GeneratedCSharpCode
        );
        Assert.IsFalse(
            result.GeneratedCSharpCode.Contains("WindowFunctionHelpers.ComputeDenseRank", StringComparison.Ordinal)
        );
    }

    [TestMethod]
    public void CompileForExecution_WhenExecutionIrRendererIsEnabledForRankWindow_ShouldRunExecutableQuery()
    {
        var compiled = CompileForExecution(
            (
                "\n"
                + "                with c as (\n"
                + "                    select 'amy' as Name, 10 as Score from #system.dual()\n"
                + "                    union all (Name, Score) select 'bea' as Name, 10 as Score from #system.dual()\n"
                + "                    union all (Name, Score) select 'cal' as Name, 5 as Score from #system.dual()\n"
                + "                )\n"
                + "                select c.Name, Rank() over (order by c.Score desc) as Rnk\n"
                + "                from c\n"
                + "                order by c.Name"
            ),
            new CompilationOptions()
        );

        var table = compiled.RunTable();

        Assert.AreEqual(3, table.Count);
        Assert.AreEqual("amy", table[0].ReadValue(0));
        Assert.AreEqual(1L, table[0].ReadValue(1));
        Assert.AreEqual("bea", table[1].ReadValue(0));
        Assert.AreEqual(1L, table[1].ReadValue(1));
        Assert.AreEqual("cal", table[2].ReadValue(0));
        Assert.AreEqual(3L, table[2].ReadValue(1));
    }

    [TestMethod]
    public void CompileForExecution_WhenExecutionIrRendererIsEnabledForDenseRankQualify_ShouldRunExecutableQuery()
    {
        var compiled = CompileForExecution(
            (
                "\n"
                + "                with c as (\n"
                + "                    select 'amy' as Name, 10 as Score from #system.dual()\n"
                + "                    union all (Name, Score) select 'bea' as Name, 10 as Score from #system.dual()\n"
                + "                    union all (Name, Score) select 'cal' as Name, 5 as Score from #system.dual()\n"
                + "                )\n"
                + "                select c.Name\n"
                + "                from c\n"
                + "                qualify DenseRank() over (order by c.Score desc) <= 1\n"
                + "                order by c.Name"
            ),
            new CompilationOptions()
        );

        var table = compiled.RunTable();

        Assert.AreEqual(2, table.Count);
        Assert.AreEqual("amy", table[0].ReadValue(0));
        Assert.AreEqual("bea", table[1].ReadValue(0));
    }

    [TestMethod]
    public void CompileForExecution_WhenExecutionIrRendererIsEnabledForMultiOrderRowNumberWindow_ShouldRunExecutableQuery()
    {
        var compiled = CompileForExecution(
            (
                "\n"
                + "                with c as (\n"
                + "                    select 'a' as Name, 1 as Score from #system.dual()\n"
                + "                    union all (Name, Score) select 'b' as Name, 1 as Score from #system.dual()\n"
                + "                    union all (Name, Score) select 'c' as Name, 2 as Score from #system.dual()\n"
                + "                )\n"
                + "                select c.Name, RowNumber() over (order by c.Score, c.Name desc) as Rn\n"
                + "                from c\n"
                + "                order by Rn"
            ),
            new CompilationOptions()
        );

        var table = compiled.RunTable();

        Assert.AreEqual(3, table.Count);
        Assert.AreEqual("b", table[0].ReadValue(0));
        Assert.AreEqual(1L, table[0].ReadValue(1));
        Assert.AreEqual("a", table[1].ReadValue(0));
        Assert.AreEqual(2L, table[1].ReadValue(1));
        Assert.AreEqual("c", table[2].ReadValue(0));
        Assert.AreEqual(3L, table[2].ReadValue(1));
    }

    [TestMethod]
    public void CompileForInspection_WhenExecutionIrRendererIsEnabledForFilteredRowNumberWindow_ShouldEmitExecutionIrWindowPlan()
    {
        var result = Inspect(
            (
                "\n"
                + "                with c as (\n"
                + "                    select 'a' as Name, 0 as Score from #system.dual()\n"
                + "                    union all (Name, Score) select 'b' as Name, 1 as Score from #system.dual()\n"
                + "                )\n"
                + "                select c.Name, RowNumber() over (order by c.Score) as Rn\n"
                + "                from c\n"
                + "                where c.Score > 0"
            ),
            new CompilationOptions()
        );

        AssertExecutionPlanDoesNotContain("ExecutionPlanUnsupported", result.ExecutionPlanText);
        Assert.Contains(
            "MaterializeFiltered [_cteRowResults.Slot0 where (c.Score > 0) -> resultWindowRows]",
            result.ExecutionPlanText
        );
        Assert.Contains(
            "ComputeRowNumberWindow [resultRowNumbers <- resultWindowRows order by c.Score ASC]",
            result.ExecutionPlanText
        );
    }

    [TestMethod]
    public void CompileForExecution_WhenExecutionIrRendererIsEnabledForFilteredRankWindow_ShouldRunExecutableQuery()
    {
        var compiled = CompileForExecution(
            (
                "\n"
                + "                with c as (\n"
                + "                    select 'amy' as Name, 0 as Score from #system.dual()\n"
                + "                    union all (Name, Score) select 'bea' as Name, 10 as Score from #system.dual()\n"
                + "                    union all (Name, Score) select 'cal' as Name, 10 as Score from #system.dual()\n"
                + "                    union all (Name, Score) select 'dee' as Name, 5 as Score from #system.dual()\n"
                + "                )\n"
                + "                select c.Name, Rank() over (order by c.Score desc) as Rnk\n"
                + "                from c\n"
                + "                where c.Score > 0\n"
                + "                order by c.Name"
            ),
            new CompilationOptions()
        );

        var table = compiled.RunTable();

        Assert.AreEqual(3, table.Count);
        Assert.AreEqual("bea", table[0].ReadValue(0));
        Assert.AreEqual(1L, table[0].ReadValue(1));
        Assert.AreEqual("cal", table[1].ReadValue(0));
        Assert.AreEqual(1L, table[1].ReadValue(1));
        Assert.AreEqual("dee", table[2].ReadValue(0));
        Assert.AreEqual(3L, table[2].ReadValue(1));
    }

    [TestMethod]
    public void CompileForInspection_WhenExecutionIrRendererIsEnabledForFramedRankingWindows_ShouldEmitExecutionIrWindowPlan()
    {
        var result = Inspect(
            (
                "\n"
                + "                with c as (\n"
                + "                    select 'amy' as Name, 1 as Score from #system.dual()\n"
                + "                    union all (Name, Score) select 'bea' as Name, 2 as Score from #system.dual()\n"
                + "                )\n"
                + "                select c.Name,\n"
                + "                       RowNumber() over (order by c.Score rows between current row and current row) as Rn,\n"
                + "                       Rank() over (order by c.Score desc range between unbounded preceding and current row) as Rnk\n"
                + "                from c"
            ),
            new CompilationOptions()
        );

        AssertExecutionPlanDoesNotContain("ExecutionPlanUnsupported", result.ExecutionPlanText);
        Assert.Contains(
            "ComputeRowNumberWindow [resultRowNumbers0 <- resultWindowRows order by c.Score ASC]",
            result.ExecutionPlanText
        );
        Assert.Contains(
            "ComputeRankWindow [resultRanks1 <- resultWindowRows order by c.Score DESC]",
            result.ExecutionPlanText
        );
    }

    [TestMethod]
    public void CompileForExecution_WhenExecutionIrRendererIsEnabledForFramedRankingWindows_ShouldRunExecutableQuery()
    {
        var compiled = CompileForExecution(
            (
                "\n"
                + "                with c as (\n"
                + "                    select 'amy' as Name, 1 as Score from #system.dual()\n"
                + "                    union all (Name, Score) select 'bea' as Name, 2 as Score from #system.dual()\n"
                + "                    union all (Name, Score) select 'cal' as Name, 3 as Score from #system.dual()\n"
                + "                )\n"
                + "                select c.Name,\n"
                + "                       c.Score,\n"
                + "                       RowNumber() over (order by c.Score rows between current row and current row) as Rn,\n"
                + "                       DenseRank() over (order by c.Score desc range between unbounded preceding and current row) as Rnk\n"
                + "                from c\n"
                + "                order by c.Score"
            ),
            new CompilationOptions()
        );

        var table = compiled.RunTable();

        Assert.AreEqual(3, table.Count);
        Assert.AreEqual("amy", table[0].ReadValue(0));
        Assert.AreEqual(1, table[0].ReadValue(1));
        Assert.AreEqual(1L, table[0].ReadValue(2));
        Assert.AreEqual(3L, table[0].ReadValue(3));
        Assert.AreEqual("bea", table[1].ReadValue(0));
        Assert.AreEqual(2, table[1].ReadValue(1));
        Assert.AreEqual(2L, table[1].ReadValue(2));
        Assert.AreEqual(2L, table[1].ReadValue(3));
        Assert.AreEqual("cal", table[2].ReadValue(0));
        Assert.AreEqual(3, table[2].ReadValue(1));
        Assert.AreEqual(3L, table[2].ReadValue(2));
        Assert.AreEqual(1L, table[2].ReadValue(3));
    }
}
