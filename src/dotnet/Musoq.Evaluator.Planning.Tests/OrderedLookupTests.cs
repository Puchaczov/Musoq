using System;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Runtime;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public sealed class OrderedLookupTests : BasicEntityTestBase
{
    private const string Lookup =
        "(select d.Id from #reuse.lookup() d where d.Value <= r.Value order by d.Value desc take 1)";
    private const string Query = "select " + Lookup + " as Result from #reuse.items() r";

    [TestMethod]
    [DataRow("d.Value <= r.Value", "d.Value desc")]
    [DataRow("d.Value < r.Value", "d.Value desc")]
    [DataRow("d.Value >= r.Value", "d.Value asc")]
    [DataRow("d.Value > r.Value", "d.Value asc")]
    [DataRow("r.Value > d.Value", "d.Value desc")]
    [DataRow("r.Value <= d.Value", "d.Value asc")]
    [DataRow("d.Key = r.Key and d.Value <= r.Value", "d.Value desc, d.Id desc")]
    [DataRow("d.Value > r.Value and r.Key = d.Key", "d.Value asc, d.Id asc")]
    [DataRow("d.Amount <= r.Amount", "d.Amount desc")]
    public void IndexedLookup_MatchesPerBindingExecution(string predicate, string order)
    {
        var sql =
            $"select (select d.Id from #reuse.lookup() d where {predicate} order by {order} take 1) as Result from #reuse.items() r";
        var optimized = Provider(true);
        var reference = Provider(false);
        using var candidate = Compile(sql, optimized);
        using var baseline = Compile(sql, reference);
        CollectionAssert.AreEqual(Read(baseline), Read(candidate));
        Assert.AreEqual(1, optimized.Openings);
        Assert.AreEqual(reference.Outer.Length, reference.Openings);
        optimized.Inner = [];
        CollectionAssert.AreEqual(new int?[optimized.Outer.Length], Read(candidate));
        Assert.AreEqual(2, optimized.Openings);
    }

    [TestMethod]
    public void FixedArguments_KeepOrderedLookupOnThePerBindingPath()
    {
        var source = Provider(true);
        using var query = Compile(Query.Replace("lookup()", "lookup(6l)", StringComparison.Ordinal), source);
        CollectionAssert.AreEqual(new int?[] { null, null, 20, 20, 20, 30, 30 }, Read(query));
        Assert.AreEqual(source.Outer.Length, source.Openings);
    }

    [TestMethod]
    public void FirstEncounterWinsEqualKeys()
    {
        var source = Provider(true);
        using var query = Compile(Query, source);
        CollectionAssert.AreEqual(new int?[] { null, null, 20, 20, 20, 30, 30 }, Read(query));
        Assert.AreEqual(1, source.Openings);
    }

    [TestMethod]
    [DataRow("d.Value <= r.Value", "d.Value asc", 1)]
    [DataRow("d.Value <= r.Value and d.Id > 0", "d.Value desc", 1)]
    [DataRow("d.Changing <= r.Value", "d.Changing desc", 1)]
    [DataRow("d.Value <= r.Value", "d.Value desc", 0)]
    public void UnsafeLookup_RetainsApply(string filter, string order, int count)
    {
        var sql =
            $"select (select d.Id from #reuse.lookup() d where {filter} order by {order} take {count}) as Result from #reuse.items() r";
        var plan = InstanceCreator.CompileForInspection(
            sql,
            Guid.NewGuid().ToString(),
            Provider(true),
            LoggerResolver,
            TestCompilationOptions
        );
        Assert.Contains("ApplyScalar", plan.ExecutionPlanText);
    }

    [TestMethod]
    public void GuardedLookup_DoesNotOpen()
    {
        var source = Provider(true);
        using var query = Compile(
            "select case when r.Key < 0 then " + Lookup + " else 0 end as Result from #reuse.items() r",
            source
        );
        Assert.IsTrue(Read(query).All(value => value == 0));
        Assert.AreEqual(0, source.Openings);
    }

    [TestMethod]
    public void ScalarWithoutLimit_RetainsCardinalityError()
    {
        var source = Provider(true);
        using var query = Compile(Query.Replace(" take 1", "", StringComparison.Ordinal), source);
        var error = Assert.Throws<Exception>(() => Read(query));
        Assert.Contains("Scalar subquery returned more than one row", error.ToString());
    }

    [TestMethod]
    public void CancelledBuild_DoesNotAffectNextExecution()
    {
        using var cancel = new CancellationTokenSource();
        var source = Provider(true);
        source.OnOpen = cancel.Cancel;
        using var query = Compile(Query, source);
        Assert.Throws<OperationCanceledException>(() => query.Run(cancel.Token).ToArray());
        source.OnOpen = null;
        Assert.AreEqual(7, Read(query).Length);
        Assert.AreEqual(2, source.Openings);
    }

    [TestMethod]
    public void NullPartition_DoesNotMatchAnotherNull()
    {
        const string sql =
            "select (select d.Id from #reuse.lookup() d where d.Value = r.Value and d.Id <= r.Id order by d.Id desc take 1) as Result from #reuse.items() r";
        var source = new ReusableSourceProvider
        {
            Outer = [new(null, 0, 9), new(1, 0, 9), new(2, 0, 9)],
            Inner = [new(null, 0, 4), new(1, 0, 5), new(1, 0, 10)],
        };
        using var query = Compile(sql, source);
        CollectionAssert.AreEqual(new int?[] { null, 5, null }, Read(query));
        Assert.AreEqual(1, source.Openings);
    }

    [TestMethod]
    public void Inspection_ExposesOnlyPermittedIndex()
    {
        var index = InstanceCreator.CompileForInspection(
            Query,
            Guid.NewGuid().ToString(),
            Provider(true),
            LoggerResolver,
            TestCompilationOptions
        );
        var apply = InstanceCreator.CompileForInspection(
            Query,
            Guid.NewGuid().ToString(),
            Provider(false),
            LoggerResolver,
            TestCompilationOptions
        );
        Assert.Contains("LazyAsOfScalar", index.ExecutionPlanText);
        Assert.Contains("ApplyScalar", apply.ExecutionPlanText);
    }

    [TestMethod]
    public void OrderedLookup_FailedBuildIsLocalToExecution()
    {
        var source = Provider(true);
        source.OnOpen = () => throw new InvalidOperationException("index input unavailable");
        using var query = Compile(Query, source);
        var error = Assert.Throws<Exception>(() => Read(query));
        Assert.Contains("index input unavailable", error.ToString());
        source.OnOpen = null;
        Assert.AreEqual(7, Read(query).Length);
        Assert.AreEqual(2, source.Openings);
    }

    private static ReusableSourceProvider Provider(bool permitted) =>
        new()
        {
            Permitted = permitted,
            Outer = [new(null), new(-2), new(1), new(1), new(2, 1), new(5, 1), new(5, 3)],
            Inner = [new(null, 0, 9), new(3, 1, 30), new(1, 0, 20), new(1, 0, 10), new(1, 0, 40), new(1, 1, 50)],
        };

    private CompiledQuery Compile(string sql, ReusableSourceProvider provider) =>
        InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            LoggerResolver,
            TestCompilationOptions
        );

    private static int?[] Read(CompiledQuery query) => query.Run().Select(row => row.GetValue<int?>(0)).ToArray();
}
