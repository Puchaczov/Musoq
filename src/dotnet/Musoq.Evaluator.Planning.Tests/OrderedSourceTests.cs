using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Evaluator.Tests.Schema.SourcePlanning;
using Musoq.Plugins;
using Musoq.Schema;
using Musoq.Schema.DataSources;
using Musoq.Schema.Managers;
using Musoq.Schema.Optimization;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public sealed class OrderedSourceTests : BasicEntityTestBase
{
    [TestMethod]
    [DataRow("select s.Id as K from #sp.items() s order by s.Id", 1, 1)]
    [DataRow("select s.Id as K from #sp.items() s where s.Id >= 2 order by s.Id take 1", 2, 2)]
    [DataRow("select s.Id as K from #sp.items() s order by s.Id skip 2 take 1", 3, 3)]
    [DataRow("select s.Id as K from #sp.items() s order by s.Id, s.Score desc", 1, 1)]
    public void GuaranteedPrefix_StopsAtFirstDemandedRow(string sql, int expected, int reads)
    {
        var provider = new OrderedProvider();
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            LoggerResolver,
            TestCompilationOptions
        );
        using var rows = query.Run().GetEnumerator();
        Assert.IsTrue(rows.MoveNext());
        Assert.AreEqual(expected, rows.Current.GetValue<int>(0));
        Assert.AreEqual(reads, provider.RowsRead);
    }

    [TestMethod]
    [DataRow("s.Id desc")]
    [DataRow("s.Id, s.Score")]
    [DataRow("s.Score desc")]
    [DataRow("s.Id + 1")]
    public void UnprovenOrder_RetainsSort(string keys)
    {
        var plan = Inspect($"select s.Id, s.Score from #sp.items() s order by {keys}");
        Assert.Contains("PhysicalSort [", plan);
    }

    [TestMethod]
    public void UndeclaredOrder_SortsShuffledInput()
    {
        using var query = InstanceCreator.CompileForExecution(
            "select s.Id from #sp.items() s order by s.Id",
            Guid.NewGuid().ToString(),
            new OrderedProvider(false),
            LoggerResolver,
            TestCompilationOptions
        );
        CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 }, query.Run().Select(row => row.GetValue<int>(0)).ToArray());
    }

    [TestMethod]
    public void StoredOrder_SurvivesDirectProjectionAndFilter()
    {
        const string sql =
            "with a as (select s.Id as K from #sp.items() s order by s.Id desc) select a.K as N from a a where a.K > 0 order by a.K desc";
        var plan = Inspect(sql);
        Assert.AreEqual(1, plan.Split("PhysicalSort", StringSplitOptions.None).Length - 1, plan);
    }

    [TestMethod]
    [DataRow("first", false)]
    [DataRow("last", true)]
    public void NullPlacementAndEqualKeys_PreserveEncounterOrder(string nulls, bool sorted)
    {
        var sql = $"select s.Id, s.Name from #sp.names() s order by s.Name asc nulls {nulls}";
        var plan = Inspect(sql);
        Assert.AreEqual(sorted, plan.Contains("PhysicalSort [", StringComparison.Ordinal), plan);
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            new OrderedProvider(),
            LoggerResolver,
            TestCompilationOptions
        );
        CollectionAssert.AreEqual(
            sorted ? new[] { 2, 3, 4, 1 } : new[] { 1, 2, 3, 4 },
            query.Run().Select(row => row.GetValue<int>(0)).ToArray()
        );
    }

    [TestMethod]
    [DataRow("select s.Id, RowNumber() over (order by s.Score asc) as Pos from #sp.items() s order by s.Id")]
    [DataRow("select s.Id, x.Id as OtherId from #sp.items() s cross apply #sp.items() x order by s.Id")]
    [DataRow(
        "select s.Id, x.Id as OtherId from #sp.items() s inner join #sp.items() x on s.Id + x.Id < 6 order by s.Id"
    )]
    public void OrderPreservingOperations_KeepLeftKeys(string sql)
    {
        var plan = Inspect(sql);
        Assert.IsFalse(plan.Contains("PhysicalSort [", StringComparison.Ordinal), plan);
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            new OrderedProvider(),
            LoggerResolver,
            TestCompilationOptions
        );
        var ids = query.Run().Select(row => row.GetValue<int>(0)).ToArray();
        Assert.IsNotEmpty(ids);
        CollectionAssert.AreEqual(ids.Order().ToArray(), ids);
    }

    [TestMethod]
    [DataRow("select s.Score, Count(1) as C from #sp.items() s group by s.Score order by s.Score")]
    [DataRow("select x.Id from #sp.items() s inner join #sp.items() x on s.Id + x.Id < 6 order by x.Id")]
    [DataRow("with a as (select 10 - s.Id as Id from #sp.items() s order by s.Id) select a.Id from a a order by a.Id")]
    public void ChangedKeyOrOrder_RetainsSorting(string sql)
    {
        var plan = Inspect(sql);
        Assert.Contains("PhysicalSort [", plan);
    }

    [TestMethod]
    public void HashJoin_PreservesOnlyProbeOrder()
    {
        const string query =
            "select s.Id, x.Id as OtherId from #sp.items() s inner join #sp.items() x on s.Id = x.Id order by ";
        var left = Inspect(query + "s.Id");
        var right = Inspect(query + "x.Id");
        Assert.Contains("PhysicalHashJoin", left);
        Assert.Contains("PhysicalHashJoin", right);
        Assert.AreEqual(
            left.Contains("[probe: s.Id]", StringComparison.Ordinal),
            !left.Contains("PhysicalSort [", StringComparison.Ordinal),
            left
        );
        Assert.AreEqual(
            right.Contains("[probe: x.Id]", StringComparison.Ordinal),
            !right.Contains("PhysicalSort [", StringComparison.Ordinal),
            right
        );
        using var compiled = InstanceCreator.CompileForExecution(
            query + "s.Id",
            Guid.NewGuid().ToString(),
            new OrderedProvider(),
            LoggerResolver,
            TestCompilationOptions
        );
        CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 }, compiled.Run().Select(row => row.GetValue<int>(0)).ToArray());
    }

    [TestMethod]
    public void DeclaredOrder_SnapshotsMutableProviderList()
    {
        var fields = new List<OrderByExpression> { new(new("Name"), OrderDirection.Descending) };
        var result = SourcePlanResult.RejectAll(SourcePlanRequest.Empty(SourceIdentity.Empty)) with
        {
            GuaranteedOrder = fields,
        };
        fields.Clear();
        Assert.AreEqual("Name", result.GuaranteedOrder.Single().Column.Name);
    }

    private string Inspect(string sql) =>
        InstanceCreator
            .CompileForInspection(
                sql,
                Guid.NewGuid().ToString(),
                new OrderedProvider(),
                LoggerResolver,
                TestCompilationOptions
            )
            .PhysicalPlanText;

    private sealed class OrderedProvider(bool ordered = true) : SchemaBase("sp", CreateLibrary()), ISchemaProvider
    {
        public int RowsRead { get; private set; }

        public ISchema GetSchema(string schema) => this;

        public override ISchemaTable GetTableByName(
            string name,
            SourceMetadataContext context,
            params object?[] parameters
        ) => new SourcePlanningTable();

        public override SourcePlanResult TryPlanSource(
            string name,
            SourcePlanRequest request,
            params object?[] parameters
        )
        {
            var result = SourcePlanResult.RejectAll(request);
            if (name == "names")
                return result with { GuaranteedOrder = [new(new("Name"), OrderDirection.Ascending)] };
            return ordered
                ? result with
                {
                    GuaranteedOrder =
                    [
                        new(new("Id"), OrderDirection.Ascending),
                        new(new("Score"), OrderDirection.Descending),
                    ],
                }
                : result;
        }

        public override RowSource<T> GetRowSource<T, TArguments>(
            string name,
            SourceExecutionContext context,
            TArguments arguments
        ) => EnsureSourceType<T, SourcePlanningEntity>(name, new CountingRows(this, ordered));

        private sealed class CountingRows(OrderedProvider owner, bool ordered) : RowSource<SourcePlanningEntity>
        {
            public override IEnumerable<IReadOnlyList<SourcePlanningEntity>> Chunks
            {
                get
                {
                    foreach (var id in ordered ? new[] { 1, 2, 3, 4 } : new[] { 2, 4, 3, 1 })
                    {
                        owner.RowsRead++;
                        yield return
                        [
                            new SourcePlanningEntity
                            {
                                Id = id,
                                Score = 5 - id,
                                Name =
                                    id == 1 ? null
                                    : id == 4 ? "Z"
                                    : "B",
                            },
                        ];
                    }
                }
            }
        }

        private static MethodsAggregator CreateLibrary()
        {
            var methods = new MethodsManager();
            methods.RegisterLibraries(new LibraryBase());
            return new MethodsAggregator(methods);
        }
    }
}
