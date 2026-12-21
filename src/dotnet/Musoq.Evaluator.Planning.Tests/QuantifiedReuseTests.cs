using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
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

    private const string FixedSql =
        "select r.Value > all (select d.Value from #reuse.lookup(6l) d) as Result from #reuse.items(8l) r";

    [TestMethod]
    [DataRow(true, 1)]
    [DataRow(false, 8)]
    public void LiteralBound_RespectsPermissionAndExecutionLifetime(bool permitted, int opens)
    {
        var source = new ReusableSourceProvider
        {
            Permitted = permitted,
            Outer = Enumerable.Range(0, 8).Select(i => new ReusableRow(i)).ToArray(),
            Inner = Enumerable.Range(0, 6).Select(i => new ReusableRow(i)).ToArray(),
        };
        using var query = Compile(FixedSql, source);
        bool?[] expected = [false, false, false, false, false, false, true, true];

        CollectionAssert.AreEqual(expected, Read(query));
        Assert.AreEqual(opens, source.Openings);
        source.Inner = [];
        Assert.IsTrue(Read(query).All(value => value == true));
        Assert.AreEqual(2 * opens, source.Openings);
    }

    [TestMethod]
    public void FixedArguments_EmptyOuterDoesNotOpenLookup()
    {
        var source = new ReusableSourceProvider { Outer = [] };
        using var query = Compile(FixedSql, source);
        Assert.IsEmpty(Read(query));
        Assert.AreEqual(0, source.Openings);
    }

    [TestMethod]
    [DataRow("6l", 1)]
    [DataRow("5l", 2)]
    [DataRow("6", 2)]
    public void OnlyEquivalentTypedBoundsShareASummary(string other, int opens)
    {
        var sql =
            $"select r.Value > all (select d.Value from #reuse.lookup(6l) d) as A, r.Value > all (select e.Value from #reuse.lookup({other}) e) as B from #reuse.items() r";
        var source = new ReusableSourceProvider();
        using var query = Compile(sql, source);
        Assert.AreEqual(source.Outer.Length, query.Run().Count());
        Assert.AreEqual(opens, source.Openings);
    }

    [TestMethod]
    [DataRow("r.Key")]
    [DataRow("r.Changing")]
    [DataRow("6.0d")]
    public void UnprovenSourceArgument_RemainsPerBinding(string argument)
    {
        var source = new ReusableSourceProvider();
        using var query = Compile(FixedSql.Replace("6l", argument, StringComparison.Ordinal), source);
        Assert.AreEqual(source.Outer.Length, Read(query).Length);
        Assert.AreEqual(source.Outer.Length, source.Openings);
    }

    [TestMethod]
    public void ParameterWithDefault_RemainsVariable()
    {
        var source = new ReusableSourceProvider();
        using var query = Compile(
            "param (bound: int = 6) " + FixedSql.Replace("6l", "$bound", StringComparison.Ordinal),
            source
        );
        Assert.AreEqual(source.Outer.Length, Read(query).Length);
        Assert.AreEqual(source.Outer.Length, source.Openings);
    }

    [TestMethod]
    public async Task ConcurrentSummaries_AreIsolatedAndPreserveUnknown()
    {
        var source = new ReusableSourceProvider();
        using var query = Compile(FixedSql, source);
        var results = await Task.WhenAll(Task.Run(() => Read(query)), Task.Run(() => Read(query)));
        bool?[] expected = [null, false, false, false, null];
        CollectionAssert.AreEqual(expected, results[0]);
        CollectionAssert.AreEqual(expected, results[1]);
        Assert.AreEqual(2, source.Openings);
    }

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
    [DataRow(Sql)]
    [DataRow(FixedSql)]
    public void Failure_DoesNotPoisonNextRun(string sql)
    {
        var source = new ReusableSourceProvider { OnOpen = () => throw new InvalidOperationException("lookup failed") };
        using var query = Compile(sql, source);
        var exception = Assert.Throws<Exception>(() => Read(query));
        Assert.Contains("lookup failed", exception.ToString());
        source.OnOpen = null;
        Assert.AreEqual(5, Read(query).Length);
        Assert.AreEqual(2, source.Openings);
    }

    [TestMethod]
    [DataRow(Sql)]
    [DataRow(FixedSql)]
    public void Cancellation_DoesNotPoisonNextRun(string sql)
    {
        using var cancel = new CancellationTokenSource();
        var source = new ReusableSourceProvider { OnOpen = cancel.Cancel };
        using var query = Compile(sql, source);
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
