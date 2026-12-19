using System;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Runtime;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public sealed class QuantifiedReuseTests : BasicEntityTestBase
{
    private const string Comparison = "r.Value > all (select d.Value from #reuse.lookup() d)";
    private const string Sql = "select " + Comparison + " as Result from #reuse.items() r";

    [TestMethod]
    [DataRow(">", "any")]
    [DataRow(">=", "some")]
    [DataRow("<", "any")]
    [DataRow("<=", "any")]
    [DataRow("=", "any")]
    [DataRow("<>", "any")]
    [DataRow(">", "all")]
    [DataRow(">=", "all")]
    [DataRow("<", "all")]
    [DataRow("<=", "all")]
    [DataRow("=", "all")]
    [DataRow("<>", "all")]
    public void Reduction_MatchesApply(string op, string quantifier)
    {
        var sql =
            $"select r.Value {op} {quantifier} (select d.Value from #reuse.lookup() d) as Result from #reuse.items() r";
        var optimized = new ReusableSourceProvider();
        var reference = new ReusableSourceProvider { Permitted = false };
        using var candidate = Compile(sql, optimized);
        using var baseline = Compile(sql, reference);
        ReusableRow[][] inputs =
        [
            optimized.Inner,
            [],
            [new(null), new(null)],
            [new(2), new(2)],
            [new(-1), new(2), new(3)],
        ];
        foreach (var rows in inputs)
        {
            reference.Inner = optimized.Inner = rows;
            CollectionAssert.AreEqual(Read(baseline), Read(candidate));
        }
        Assert.AreEqual(inputs.Length, optimized.Openings);
        Assert.AreEqual(inputs.Length * reference.Outer.Length, reference.Openings);
    }

    [TestMethod]
    public void DecimalAndNegation_MatchApply()
    {
        const string sql =
            "select not (r.Amount < any (select d.Amount from #reuse.lookup() d)) as Result from #reuse.items() r";
        var source = new ReusableSourceProvider();
        using var candidate = Compile(sql, source);
        using var baseline = Compile(sql, new ReusableSourceProvider { Permitted = false });
        CollectionAssert.AreEqual(Read(baseline), Read(candidate));
        Assert.AreEqual(1, source.Openings);
    }

    [TestMethod]
    public void EquivalentScans_ShareWithinOneRun()
    {
        const string sql =
            "select "
            + Comparison
            + " as A, r.Value < any (select e.Value from #reuse.lookup() e) as B from #reuse.items() r";
        var source = new ReusableSourceProvider();
        using var query = Compile(sql, source);
        Assert.AreEqual(5, query.Run().Count());
        Assert.AreEqual(1, source.Openings);
        source.Inner = [];
        Assert.IsTrue(query.Run().All(row => row.GetValue<bool?>(0) == true && row.GetValue<bool?>(1) == false));
        Assert.AreEqual(2, source.Openings);
    }

    [TestMethod]
    [DataRow("case when r.Key > 0 then " + Comparison + " else false end")]
    [DataRow("r.Key > 0 and " + Comparison)]
    [DataRow("r.Key = 0 or " + Comparison)]
    public void UnreachedComparison_DoesNotOpen(string expression)
    {
        var source = new ReusableSourceProvider();
        using var query = Compile($"select {expression} as Result from #reuse.items() r", source);
        Assert.AreEqual(5, query.Run().Count());
        Assert.AreEqual(0, source.Openings);
    }

    [TestMethod]
    public void MissingReplayabilityOrPermission_LeavesApply()
    {
        foreach (
            var source in new[]
            {
                new ReusableSourceProvider { Replayable = false },
                new ReusableSourceProvider { Permitted = false },
            }
        )
        {
            using var query = Compile(Sql, source);
            Read(query);
            Assert.AreEqual(5, source.Openings);
        }
    }

    [TestMethod]
    public void Failure_DoesNotPoisonNextRun()
    {
        var source = new ReusableSourceProvider { OnOpen = () => throw new InvalidOperationException("lookup failed") };
        using var query = Compile(Sql, source);
        var exception = Assert.Throws<Exception>(() => Read(query));
        Assert.Contains("lookup failed", exception.ToString());
        source.OnOpen = null;
        Assert.AreEqual(5, Read(query).Length);
        Assert.AreEqual(2, source.Openings);
    }

    [TestMethod]
    public void Cancellation_DoesNotPoisonNextRun()
    {
        using var cancel = new CancellationTokenSource();
        var source = new ReusableSourceProvider { OnOpen = cancel.Cancel };
        using var query = Compile(Sql, source);
        Assert.Throws<OperationCanceledException>(() => query.Run(cancel.Token).ToArray());
        source.OnOpen = null;
        Assert.AreEqual(5, Read(query).Length);
        Assert.AreEqual(2, source.Openings);
    }

    [TestMethod]
    public void VolatileGetter_RemainsObservableOnEachBinding()
    {
        var row = new ReusableRow(2);
        var source = new ReusableSourceProvider { Inner = [row] };
        using var query = Compile(Sql.Replace("d.Value", "d.Changing", StringComparison.Ordinal), source);
        Read(query);
        Assert.AreEqual(source.Outer.Length, source.Openings);
        Assert.AreEqual(source.Outer.Length, row.Reads);
    }

    [TestMethod]
    public void CorrelatedFilter_KeepsPerBindingEvaluation()
    {
        const string sql =
            "select r.Value > all (select d.Value from #reuse.lookup() d where d.Key = r.Key) as Result from #reuse.items() r";
        var source = new ReusableSourceProvider();
        using var query = Compile(sql, source);
        using var baseline = Compile(sql, new ReusableSourceProvider { Permitted = false });
        CollectionAssert.AreEqual(Read(baseline), Read(query));
        Assert.AreEqual(source.Outer.Length, source.Openings);
    }

    [TestMethod]
    public void Membership_UsesSummaryAndMatchesApply()
    {
        const string sql = "select r.Value in (select d.Value from #reuse.lookup() d) as Result from #reuse.items() r";
        var source = new ReusableSourceProvider();
        using var query = Compile(sql, source);
        using var baseline = Compile(sql, new ReusableSourceProvider { Permitted = false });
        CollectionAssert.AreEqual(Read(baseline), Read(query));
        Assert.AreEqual(1, source.Openings);
    }

    [TestMethod]
    public void Inspection_ExposesSelectedStrategy()
    {
        var inspection = InstanceCreator.CompileForInspection(
            Sql,
            Guid.NewGuid().ToString(),
            new ReusableSourceProvider(),
            LoggerResolver,
            TestCompilationOptions
        );
        Assert.Contains("LazyExtremaAll", inspection.ExecutionPlanText);
        var fallback = InstanceCreator.CompileForInspection(
            Sql,
            Guid.NewGuid().ToString(),
            new ReusableSourceProvider { Permitted = false },
            LoggerResolver,
            TestCompilationOptions
        );
        Assert.Contains("ApplyAll", fallback.ExecutionPlanText);
    }

    private CompiledQuery Compile(string sql, ReusableSourceProvider provider) =>
        InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            LoggerResolver,
            TestCompilationOptions
        );

    private static bool?[] Read(CompiledQuery query) => query.Run().Select(row => row.GetValue<bool?>(0)).ToArray();
}
