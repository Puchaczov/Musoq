using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Exceptions;
using Musoq.Evaluator.IR.Execution;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Runtime.Exceptions;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public sealed class IntervalPlanContractTests : BasicEntityTestBase
{
    private const string Join = " from #A.Entities() a inner join #B.Entities() b on ";
    private const string Overlap = "(a.Id,a.NullableValue) overlaps (b.Id,b.NullableValue)";

    private static BasicSchemaProvider<BasicEntity> Provider()
    {
        var rows = Enumerable
            .Range(0, 40)
            .Select(i => new BasicEntity
            {
                Id = i,
                NullableValue = i + 2,
                Money = i,
            })
            .ToArray();
        return new(new Dictionary<string, IEnumerable<BasicEntity>> { ["#A"] = rows, ["#B"] = rows });
    }

    [TestMethod]
    [DataRow("Interval(a.Id,40)", "Interval(5,10)", true)]
    [DataRow("Interval(a.Id,a.NullableValue)", "Interval(5,10)", false)]
    [DataRow("Interval(a.Id,a.Id+3)", "Interval(5,10)", false)]
    [DataRow("Interval(a.Money,40d)", "Interval(5d,10d)", false)]
    public void PositiveIntersectionRequiresStableTotalBounds(string left, string right, bool direct)
    {
        var provider = Provider();
        var sql = $"select a.Id from #A.Entities() a where Duration(Intersection({left},{right})) > 0L";
        var analysis = InstanceCreator.CreateForAnalyze(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            LoggerResolver,
            TestCompilationOptions
        );
        var plan = PhysicalPlanPrinter.Print(analysis.PhysicalPlan!);
        Assert.AreEqual(direct, plan.Contains("PositiveIntersection", StringComparison.Ordinal), plan);
    }

    [TestMethod]
    public void PositiveIntersectionStillValidatesSecondConstructorAfterEmptyFirst()
    {
        var sql =
            "select a.Id from #A.Entities() a where Duration(Intersection(Interval(a.Id,a.Id),Interval(40,a.Id)))>0L";
        using var compiled = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            Provider(),
            LoggerResolver,
            TestCompilationOptions
        );
        var error = Assert.Throws<Exception>(() =>
        {
            using var rows = compiled.RunTable();
            _ = rows.Count;
        });
        Assert.IsInstanceOfType<ReversedIntervalException>(error.GetBaseException());
    }

    [TestMethod]
    [DataRow(Overlap + " and a.Id=b.Id", true, 40)]
    [DataRow("a.Id=b.Id and a.Money=b.Money and " + Overlap, false, 40)]
    [DataRow("a.Population=b.Population and a.Money=b.Money and " + Overlap, true, 40)]
    [DataRow("a.Id<b.Id and " + Overlap, true, 39)]
    [DataRow(Overlap + " or a.Id=b.Id", false, 118)]
    [DataRow("not (" + Overlap + ")", false, 1482)]
    public void RequiredBounds_ShouldDriveIndexSelection(string predicate, bool indexed, int expected)
    {
        var sql = "select a.Id,b.Id" + Join + predicate;
        var provider = Provider();
        var analysis = InstanceCreator.CreateForAnalyze(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            LoggerResolver,
            TestCompilationOptions
        );
        var plan = PhysicalPlanPrinter.Print(analysis.PhysicalPlan!);
        Assert.AreEqual(indexed, plan.Contains("[paired:", StringComparison.Ordinal), plan);
        if (predicate.StartsWith("a.Id=b.Id and", StringComparison.Ordinal))
            Assert.Contains("PhysicalHashJoin", plan);
        using var compiled = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            LoggerResolver,
            TestCompilationOptions
        );
        using var table = compiled.RunTable();
        Assert.AreEqual(expected, table.Count);
    }

    [TestMethod]
    public void TrailingEquality_ShouldNotHideReversedEndpointOnDifferentPartition()
    {
        const string reversed = "(a.Id,a.Id-1) overlaps (b.Id,b.Id+2)";
        const string noMatch = "a.Id=b.Id+1000";
        var provider = Provider();
        using var guarded = InstanceCreator.CompileForExecution(
            "select a.Id" + Join + noMatch + " and " + reversed,
            Guid.NewGuid().ToString(),
            provider,
            LoggerResolver,
            TestCompilationOptions
        );
        using var empty = guarded.RunTable();
        Assert.AreEqual(0, empty.Count);
        using var exposed = InstanceCreator.CompileForExecution(
            "select a.Id" + Join + reversed + " and " + noMatch,
            Guid.NewGuid().ToString(),
            provider,
            LoggerResolver,
            TestCompilationOptions
        );
        var failure = Assert.Throws<Exception>(() =>
        {
            using var table = exposed.RunTable();
            _ = table.Count;
        });
        Assert.IsInstanceOfType<ReversedIntervalException>(failure.GetBaseException());
    }

    [TestMethod]
    [DataRow("a.NullableValue", true)]
    [DataRow("b.NullableValue", false)]
    public void SharedProjection_ShouldRequireIdenticalArguments(string end, bool reuse)
    {
        const string args = "a.Id,a.NullableValue,b.Id,b.NullableValue";
        var sql =
            $"select a.Id,b.Id,OverlapStart({args}) as Lo,OverlapEnd({args}) as Hi,OverlapDuration(a.Id,{end},b.Id,b.NullableValue) as D"
            + Join
            + Overlap
            + " order by a.Id,b.Id";
        var provider = Provider();
        var analysis = InstanceCreator.CreateForAnalyze(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            LoggerResolver,
            TestCompilationOptions
        );
        var plan = ExecutionPlanPrinter.Print(analysis.OptimizedExecutionPlan!);
        Assert.AreEqual(reuse, plan.Contains("MatchedDuration(", StringComparison.Ordinal), plan);
        using var compiled = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            LoggerResolver,
            TestCompilationOptions
        );
        using var result = compiled.RunTable();
        var expected = (
            from a in Enumerable.Range(0, 40)
            from b in Enumerable.Range(0, 40)
            where Math.Abs(a - b) < 2
            let lo = Math.Max(a, b)
            let hi = Math.Min(a, b) + 2
            select new object?[] { a, b, lo, hi, (long)(reuse ? hi : b + 2) - lo }
        ).ToArray();
        TableMaterializationTestHelper.AssertRowsInOrder(result, expected);
    }
}
