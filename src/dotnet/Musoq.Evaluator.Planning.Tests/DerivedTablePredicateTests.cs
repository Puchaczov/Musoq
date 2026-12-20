using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Evaluator.Tests.Schema.SourcePlanning;
using Musoq.Schema.Optimization;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public sealed class DerivedTablePredicateTests : BasicEntityTestBase
{
    private const string Body = "select a.Id, a.Score from #sp.items() a where a.Score >= 15";
    private const string Inline = "select d.Id from (" + Body + ") d";
    private const string Named = "with d as (" + Body + ") select d.Id from d";

    [TestMethod]
    [DataRow(Inline, SourcePlanningMode.AcceptPredicate, 4)]
    [DataRow(Named, SourcePlanningMode.AcceptPredicate, 4)]
    [DataRow(Inline, SourcePlanningMode.RejectAll, 8)]
    [DataRow(Named, SourcePlanningMode.RejectAll, 8)]
    [DataRow("select e.Id from (" + Inline + ") e", SourcePlanningMode.AcceptPredicate, 4)]
    public void InnerFilterReachesItsOwnSource(string sql, SourcePlanningMode mode, int transferred)
    {
        var (ids, recorder) = Execute(sql, mode);
        CollectionAssert.AreEqual(new[] { 2, 4, 6, 8 }, ids);
        var request = recorder.Requests.Single();
        Assert.AreEqual("a", request.Identity.Alias);
        Assert.IsTrue(
            request.Predicate
                is SourcePredicateComparison
                {
                    Operator: SourcePredicateComparisonOperator.GreaterOrEqual,
                    Left: SourcePredicateColumn { Column.Name: "Score" }
                }
        );
        var plan = recorder.ExecutionPlans.Single();
        Assert.AreEqual(request.Identity.SourceContextId, plan.Identity.SourceContextId);
        Assert.AreEqual(mode == SourcePlanningMode.AcceptPredicate, plan.AcceptedPredicate != null);
        Assert.AreEqual(transferred, recorder.SourceRowsProduced);
    }

    [TestMethod]
    public void PartialAcceptanceRetainsTheSecondInnerCondition()
    {
        var (ids, recorder) = Execute(
            "select d.Id from (" + Body + " and a.Id < 7) d",
            SourcePlanningMode.AcceptFirstPredicate
        );
        CollectionAssert.AreEqual(new[] { 2, 4, 6 }, ids);
        Assert.IsInstanceOfType<SourcePredicateLogical>(recorder.Requests.Single().Predicate);
        Assert.IsInstanceOfType<SourcePredicateComparison>(recorder.ExecutionPlans.Single().AcceptedPredicate);
        Assert.AreEqual(4, recorder.SourceRowsProduced);
    }

    [TestMethod]
    public void RepeatedAliasInDifferentDerivedTablesBindsToTheCorrectSource()
    {
        const string query =
            "select d.Id from ("
            + Body
            + ") d inner join (select a.Id from #sp.items() a where a.Id < 5) e on d.Id=e.Id";
        var (ids, recorder) = Execute(query, SourcePlanningMode.AcceptPredicate);
        CollectionAssert.AreEqual(new[] { 2, 4 }, ids);
        var offers = recorder.Requests.ToDictionary(r => r.Identity.SourceContextId, r => r.Predicate);
        Assert.HasCount(2, offers);
        Assert.IsTrue(
            recorder.ExecutionPlans.All(p =>
                p.AcceptedPredicate != null && p.AcceptedPredicate == offers[p.Identity.SourceContextId]
            )
        );
        Assert.AreEqual(8, recorder.SourceRowsProduced);
    }

    [TestMethod]
    [DataRow("select d.Id from (select distinct a.Id, a.Score from #sp.items() a) d where d.Score >= 15")]
    [DataRow("select d.Id from (select a.Id, a.Score from #sp.items() a take 2) d where d.Score >= 15")]
    [DataRow(
        "select d.Id from (select a.Id, Sum(a.Score) as Total from #sp.items() a group by a.Id) d where d.Total >= 15"
    )]
    [DataRow(
        "select d.Id from (select a.Id, RowNumber() over (order by a.Id) as Position from #sp.items() a) d where d.Position > 2"
    )]
    public void OuterFilterStaysOutsideTheDerivedTable(string sql)
    {
        var (_, recorder) = Execute(sql, SourcePlanningMode.AcceptPredicate);
        Assert.IsNull(recorder.Requests.Single().Predicate);
        Assert.IsNull(recorder.ExecutionPlans.Single().AcceptedPredicate);
    }

    private (int[] Ids, SourcePlanningRecorder Recorder) Execute(string sql, SourcePlanningMode mode)
    {
        var rows = new[] { 10, 20, 5, 30, -5, 15, 0, 20 }
            .Select((score, index) => new SourcePlanningEntity { Id = index + 1, Score = score })
            .ToArray();
        var provider = SourcePlanningSchemaProvider.CreateSingle(mode, rows);
        using var compiled = CreateAndRunVirtualMachine(sql, schemaProvider: provider);
        var ids = compiled.RunTable().Select(row => (int)row.ReadValue(0)!).Order().ToArray();
        return (ids, provider.Recorder);
    }
}
