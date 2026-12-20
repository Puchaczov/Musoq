using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Evaluator.Tests.Schema.SourcePlanning;
using Musoq.Schema.Optimization;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public sealed class SourcePredicateInspectionTests : BasicEntityTestBase
{
    [TestMethod]
    [DataRow("s.Score + 1 > 5")]
    [DataRow("s.Score between s.Id and 20")]
    [DataRow("s.Name like 'al%'")]
    public void UnsupportedCandidateRemainsInCore(string predicate)
    {
        var (result, recorder) = Inspect(
            $"select s.Id from #sp.items() s where {predicate}",
            SourcePlanningMode.AcceptPredicate
        );
        Assert.IsNull(recorder.Requests.Single().Predicate);
        Assert.IsNull(recorder.ExecutionPlans.Single().AcceptedPredicate);
        Assert.Contains("-> Candidate", result.PlanningText);
        Assert.DoesNotContain("-> Pushed", result.PlanningText);
        Assert.Contains("offered: none | accepted: none", result.PhysicalPlanText);
        Assert.Contains("Core filter: ", result.PlanningText);
    }

    [TestMethod]
    [DataRow(SourcePlanningMode.AcceptFirstPredicate, "(s.Score >= 0)", "(s.Id <= 2)")]
    [DataRow(SourcePlanningMode.RejectAll, "none", "((s.Score >= 0) AND (s.Id <= 2))")]
    public void NegotiatedPredicatesMatchTheSourceAndRemainingFilter(
        SourcePlanningMode mode,
        string accepted,
        string retained
    )
    {
        const string query = "select s.Id from #sp.items() s where s.Score >= 0 and s.Id <= 2";
        var (result, recorder) = Inspect(query, mode);

        var request = recorder.Requests.Single();
        Assert.IsInstanceOfType<SourcePredicateLogical>(request.Predicate);
        Assert.AreEqual(
            recorder.PlanResults.Single().AcceptedPredicate,
            recorder.ExecutionPlans.Single().AcceptedPredicate
        );
        var expected =
            $"Source [{request.Identity.SourceContextId}] s | offered: (s.Score >= 0), (s.Id <= 2) | accepted: {accepted}";
        Assert.Contains(expected, result.PlanningText);
        Assert.Contains(expected, result.PhysicalPlanText);
        Assert.Contains($"Core filter: {retained}", result.PlanningText);
        Assert.DoesNotContain("[pushdown:", result.PhysicalPlanText);
    }

    [TestMethod]
    public void AcceptedJoinCandidateStillShowsTheJoinGuard()
    {
        const string query = "select s.Id from #sp.items() s inner join #sp.items() b on s.Id = b.Id and b.Score >= 5";
        var (result, recorder) = Inspect(query, SourcePlanningMode.AcceptPredicate);
        var request = recorder.Requests.Single(r => r.Identity.Alias == "b");
        Assert.IsInstanceOfType<SourcePredicateComparison>(request.Predicate);
        Assert.Contains(
            $"Source [{request.Identity.SourceContextId}] b | offered: (b.Score >= 5) | accepted: (b.Score >= 5)",
            result.PhysicalPlanText
        );
        Assert.Contains("Core join guard: (b.Score >= 5)", result.PlanningText);
    }

    [TestMethod]
    public void ReusedAliasIdentifiesEachCteBySourceContext()
    {
        const string query =
            "with x as (select s.Id from #sp.items() s where s.Score > 3), y as (select s.Id from #sp.items() s where s.Score < 9) select x.Id from x inner join y on x.Id = y.Id";
        var (result, recorder) = Inspect(query, SourcePlanningMode.AcceptPredicate);
        var lower = recorder.Requests.Single(r =>
            r.Predicate is SourcePredicateComparison { Operator: SourcePredicateComparisonOperator.GreaterThan }
        );
        var upper = recorder.Requests.Single(r =>
            r.Predicate is SourcePredicateComparison { Operator: SourcePredicateComparisonOperator.LessThan }
        );
        Assert.AreNotEqual(lower.Identity.SourceContextId, upper.Identity.SourceContextId);
        Assert.Contains(
            $"Source [{lower.Identity.SourceContextId}] s | offered: (s.Score > 3)",
            result.PhysicalPlanText
        );
        Assert.Contains(
            $"Source [{upper.Identity.SourceContextId}] s | offered: (s.Score < 9)",
            result.PhysicalPlanText
        );
    }

    private (QueryInspectionResult Result, SourcePlanningRecorder Recorder) Inspect(
        string query,
        SourcePlanningMode mode
    )
    {
        var rows = SourcePlanningRows.CreateDefault();
        var provider = SourcePlanningSchemaProvider.CreateSingle(mode, rows);
        var inspection = InstanceCreator.CompileForInspection(
            query,
            Guid.NewGuid().ToString(),
            provider,
            LoggerResolver,
            TestCompilationOptions
        );
        var runtime = SourcePlanningSchemaProvider.CreateSingle(mode, rows);
        _ = CreateAndRunVirtualMachine(query, schemaProvider: runtime).RunTable().ToList();
        return (inspection, runtime.Recorder);
    }
}
