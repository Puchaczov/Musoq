using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Evaluator.Tests.Schema.SourcePlanning;
using Musoq.Runtime;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public sealed class JoinKeyGuardTests : BasicEntityTestBase
{
    private const string Join = "from #left.items() a join #right.items() b on a.Name = b.Name ";
    private const string Guard = "a.Name <> ''";
    private const string Regex = "a.Category rlike 'failed'";
    private const string Filter = Guard + " and a.Score = 1 and " + Regex + " and b.Score = 2";

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void LeadingKeyGuard_ShouldReduceCandidatePairsEvenWhenTheSourceDeclines(bool reject)
    {
        var provider = Provider(reject);
        using var query = InstanceCreator.CompileForExecution(
            "select a.Id, b.Id " + Join + "where " + Filter,
            Guid.NewGuid().ToString(),
            provider,
            LoggerResolver,
            TestCompilationOptions.WithInstrumentationMode(QueryInstrumentationMode.Full),
            TestContext.CancellationToken
        );
        var profile = query.RunWithProfile(TestContext.CancellationToken);
        using var table = profile.Rows.ToTestTable();
        TableMaterializationTestHelper.AssertRowsUnordered(table, [1, 3], [1, 4], [2, 3], [2, 4]);
        var left = provider.Recorder.Requests.Single(r => r.Identity.Alias == "a");
        var predicate = Assert.IsInstanceOfType<SourcePredicateComparison>(left.Predicate);
        Assert.AreEqual(SourcePredicateComparisonOperator.NotEqual, predicate.Operator);
        Assert.AreEqual("Name", Assert.IsInstanceOfType<SourcePredicateColumn>(predicate.Left).Column.Name);
        Assert.IsNull(provider.Recorder.Requests.Single(r => r.Identity.Alias == "b").Predicate);
        var plan = provider.Recorder.ExecutionPlans.Single(p => p.Identity.Alias == "a");
        Assert.AreEqual(reject, plan.AcceptedPredicate == null);
        var probe = profile.Profile.Operators.Single(op => op.Name == "HashProbe");
        Assert.AreEqual(4L, probe.InputRows);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void DistinctTraceCount_ShouldPreserveMultiplicityUntilDistinct(bool reject)
    {
        var provider = Provider(reject);
        var sql =
            "with hits as (select distinct a.Name as Trace "
            + Join
            + "where "
            + Filter
            + ") select Count(h.Trace) as N from hits h";
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            LoggerResolver,
            TestCompilationOptions.WithInstrumentationMode(QueryInstrumentationMode.Full),
            TestContext.CancellationToken
        );
        var result = query.RunWithProfile(TestContext.CancellationToken);
        Assert.AreEqual(1L, Convert.ToInt64(result.Rows.Single().ReadValue(0)));
        Assert.AreEqual(4L, result.Profile.Operators.Single(op => op.Name == "HashProbe").InputRows);
        Assert.IsTrue(result.Profile.Operators.Any(op => op.Name == "ForEach" && op.InputRows == 16));
        Assert.IsTrue(
            provider
                .Recorder.Requests.Single(r => r.Identity.Alias == "b")
                .RequiredColumns.All(c => c.Name != "Category")
        );
    }

    [TestMethod]
    [DataRow(Regex + " and " + Guard)]
    [DataRow(Guard + " or " + Regex)]
    [DataRow("a.Category <> '' and " + Regex)]
    [DataRow("a.Score / b.Score > 1 and " + Guard + " and " + Regex)]
    public void NonLeadingOrNullableGuards_ShouldKeepTheOriginalEvaluationBoundary(string predicate)
    {
        var provider = Provider(false);
        using var query = CreateAndRunVirtualMachine(
            "select a.Id " + Join + "where " + predicate,
            schemaProvider: provider
        );
        Assert.IsTrue(provider.Recorder.Requests.All(r => r.Predicate == null));
    }

    [TestMethod]
    [DataRow("left outer join", "a.Name = b.Name")]
    [DataRow("full outer join", "a.Name = b.Name")]
    [DataRow("join", "a.Name = b.Name and b.Category::int = 1")]
    public void OuterOrThrowingJoin_ShouldKeepTheFilterAfterTheJoin(string join, string on)
    {
        var provider = Provider(false);
        using var query = CreateAndRunVirtualMachine(
            $"select a.Id from #left.items() a {join} #right.items() b on {on} where {Filter}",
            schemaProvider: provider
        );
        Assert.IsTrue(provider.Recorder.Requests.All(r => r.Predicate == null));
    }

    [TestMethod]
    public void VolatileKey_ShouldNeverMove()
    {
        var provider = new RegexPlanningSchemaProvider(Rows()) { VolatileName = true };
        using var query = CreateAndRunVirtualMachine(
            "select a.Id " + Join + "where " + Filter,
            schemaProvider: provider
        );
        Assert.IsTrue(provider.Recorder.Requests.All(r => r.Predicate == null));
    }

    private static RegexPlanningSchemaProvider Provider(bool reject) => new(Rows()) { RejectAll = reject };

    private static SourcePlanningEntity[] Rows() =>
        [
            new()
            {
                Id = 1,
                Name = "same",
                Score = 1,
                Category = "failed",
            },
            new()
            {
                Id = 2,
                Name = "same",
                Score = 1,
                Category = "failed",
            },
            new()
            {
                Id = 3,
                Name = "same",
                Score = 2,
            },
            new()
            {
                Id = 4,
                Name = "same",
                Score = 2,
            },
            new()
            {
                Id = 5,
                Name = "",
                Score = 1,
                Category = "failed",
            },
            new()
            {
                Id = 6,
                Name = "",
                Score = 2,
            },
            new()
            {
                Id = 7,
                Name = null,
                Score = 1,
                Category = "failed",
            },
            new()
            {
                Id = 8,
                Name = null,
                Score = 2,
            },
        ];
}
