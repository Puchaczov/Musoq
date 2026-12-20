using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Evaluator.Tests.Schema.SourcePlanning;
using Musoq.Runtime;
using Musoq.Schema;
using Musoq.Schema.Optimization;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public sealed class LeftJoinSourcePredicateTests : BasicEntityTestBase
{
    private const string Join =
        "select a.Id as L,b.Id as R from #left.items() a left outer join #right.items() b on a.JoinKey=b.JoinKey";
    private const string Filtered = Join + " and b.Score >= 20";
    private const string Prefiltered =
        "with upfront as (select x.Id,x.JoinKey from #right.items() x where x.Score >= 20) select a.Id as L,b.Id as R from #left.items() a left outer join upfront b on a.JoinKey=b.JoinKey";
    private static readonly string[] Expected =
    [
        "1:12",
        "2:12",
        "3:13",
        "4:null",
        "5:null",
        "6:null",
        "7:null",
        "8:null",
    ];

    [TestMethod]
    [DataRow(Filtered, SourcePlanningMode.AcceptPredicate, 3)]
    [DataRow(Filtered, SourcePlanningMode.RejectAll, 7)]
    [DataRow(Prefiltered, SourcePlanningMode.AcceptPredicate, 3)]
    public void RightOnlyConditionPreservesUnmatchedRows(string query, SourcePlanningMode mode, int transfers)
    {
        var (rows, provider) = Execute(query, mode);
        CollectionAssert.AreEqual(Expected, rows);
        Assert.IsNull(provider.Left.Requests.Single().Predicate);
        var request = provider.Right.Requests.Single();
        Assert.IsTrue(
            request.Predicate
                is SourcePredicateComparison
                {
                    Operator: SourcePredicateComparisonOperator.GreaterOrEqual,
                    Left: SourcePredicateColumn { Column.Name: "Score" }
                }
        );
        var plan = provider.Right.ExecutionPlans.Single();
        Assert.AreEqual(request.Identity.SourceContextId, plan.Identity.SourceContextId);
        Assert.AreEqual(mode == SourcePlanningMode.AcceptPredicate, plan.AcceptedPredicate != null);
        Assert.AreEqual(transfers, provider.Right.SourceRowsProduced);
    }

    [TestMethod]
    [DataRow(SourcePlanningMode.AcceptFirstPredicate, 3)]
    [DataRow(SourcePlanningMode.AcceptPredicate, 2)]
    public void AcceptedBoundsKeepTheOnGuardAndDuplicateMatches(SourcePlanningMode mode, int transferred)
    {
        var (rows, provider) = Execute(Join + " and b.Opt between 20 and 30 and a.Id >= 2", mode, true);
        CollectionAssert.AreEqual(
            new[] { "1:null", "2:12", "2:18", "3:null", "4:null", "5:null", "6:null", "7:null", "8:null" },
            rows
        );
        Assert.IsNull(provider.Left.Requests.Single().Predicate);
        Assert.IsInstanceOfType<SourcePredicateLogical>(provider.Right.Requests.Single().Predicate);
        Assert.AreEqual(transferred, provider.Right.SourceRowsProduced);
    }

    [TestMethod]
    [DataRow(Join + " where b.Score >= 20")]
    [DataRow(Join + " and a.Id >= 2")]
    [DataRow(Join + " and b.Id > a.Id")]
    [DataRow(Join + " and b.Score >= 20 and 100 / b.Id > 2")]
    [DataRow(
        "select a.Id as L,b.Id as R from #left.items() a full outer join #right.items() b on a.JoinKey=b.JoinKey and b.Score>=20"
    )]
    public void OtherBoundariesNeverFilterEitherSource(string sql)
    {
        var (_, provider) = Execute(sql, SourcePlanningMode.AcceptPredicate);
        Assert.IsNull(provider.Left.Requests.Single().Predicate);
        Assert.IsNull(provider.Right.Requests.Single().Predicate);
    }

    [TestMethod]
    public void AcceptedRightFilterKeepsItsOriginalOnGuard()
    {
        var inspection = Musoq.Converter.InstanceCreator.CompileForInspection(
            Filtered,
            Guid.NewGuid().ToString(),
            new JoinSources(SourcePlanningMode.AcceptPredicate, false),
            LoggerResolver,
            TestCompilationOptions
        );
        Assert.Contains("accepted: (b.Score >= 20)", inspection.PlanningText);
        Assert.Contains("Core join guard: (b.Score >= 20)", inspection.PlanningText);
    }

    [TestMethod]
    [DataRow(SourcePlanningMode.AcceptPredicate)]
    [DataRow(SourcePlanningMode.RejectAll)]
    public void OnConditionDoesNotInventAWherePhase(SourcePlanningMode mode)
    {
        using var compiled = CreateAndRunVirtualMachine(Filtered, schemaProvider: new JoinSources(mode, false));
        var phases = new System.Collections.Generic.List<QueryPhase>();
        compiled.PhaseChanged += (_, args) => phases.Add(args.Phase);
        _ = compiled.RunTable().Count;
        Assert.Contains(QueryPhase.Select, phases);
        Assert.DoesNotContain(QueryPhase.Where, phases);
    }

    private (string[] Rows, JoinSources Provider) Execute(
        string query,
        SourcePlanningMode mode,
        bool extraMatch = false
    )
    {
        var provider = new JoinSources(mode, extraMatch);
        using var compiled = CreateAndRunVirtualMachine(query, schemaProvider: provider);
        var rows = compiled
            .RunTable()
            .Select(row => $"{row.ReadValue(0) ?? "null"}:{row.ReadValue(1) ?? "null"}")
            .Order()
            .ToArray();
        return (rows, provider);
    }

    private sealed class JoinSources(SourcePlanningMode mode, bool extraMatch) : ISchemaProvider
    {
        public SourcePlanningRecorder Left { get; } = new();
        public SourcePlanningRecorder Right { get; } = new();

        public ISchema GetSchema(string schema)
        {
            if (string.Equals(schema.TrimStart('#'), "left", StringComparison.OrdinalIgnoreCase))
                return new SourcePlanningSchema(
                    "#left",
                    [
                        Row(1, 1, 0),
                        Row(2, 1, 0),
                        Row(3, 2, 0),
                        Row(4, 3, 0),
                        Row(5, 4, 0),
                        Row(6, 5, 0),
                        Row(7, 7, 0),
                        Row(8, 8, 0),
                    ],
                    mode,
                    Left
                );
            SourcePlanningEntity[] right =
            [
                Row(11, 1, 7),
                Row(12, 1, 30),
                Row(13, 2, 20),
                Row(14, 3, -10),
                Row(15, 4, 0),
                Row(16, 6, 40),
                Row(17, 8, 2),
            ];
            if (extraMatch)
                right = [.. right, Row(18, 1, 25)];
            return new SourcePlanningSchema("#right", right, mode, Right);
        }

        private static SourcePlanningEntity Row(int id, int key, int score) =>
            new()
            {
                Id = id,
                JoinKey = key,
                Score = score,
                Opt = id == 13 ? null : score,
            };
    }
}
