using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Components;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Evaluator.Tests.Schema.Wildcard;
using Musoq.Runtime;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public sealed class QueryProgressIntegrationTests : BasicEntityTestBase
{
    [TestMethod]
    [DataRow(false, false)]
    [DataRow(true, false)]
    [DataRow(false, true)]
    [DataRow(true, true)]
    public async Task RepeatedSubqueriesCompleteProgressOnceAfterAllScans(bool quantified, bool asynchronous)
    {
        const string correlated = "(select d.Id from #B.Entities() d where d.Id <= r.Id order by d.Id desc take 1)";
        const string comparison = "r.Id > all (select d.Id from #B.Entities() d)";
        var sql = $"select r.Id, {(quantified ? comparison : correlated)} as Result from #A.Entities() r order by r.Id";
        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            ["#A"] = Enumerable.Range(1, 8).Select(id => new BasicEntity { Id = id }).ToArray(),
            ["#B"] = Enumerable.Range(1, 3).Select(id => new BasicEntity { Id = id }).ToArray(),
        };
        using var vm = CreateAndRunVirtualMachine(sql, sources);
        var ends = 0;
        var endsAtCompletion = 0;
        var events = new List<QueryProgressEventArgs>();
        vm.PhaseChanged += (_, phase) =>
        {
            if (phase.Phase == QueryPhase.End && phase.QueryId == "Subquery0")
                ends++;
        };
        vm.QueryProgress += (_, progress) =>
        {
            events.Add(progress);
            if (progress.IsFinal)
                endsAtCompletion = ends;
        };

        using var result = asynchronous
            ? await vm.RunAsync(TestContext.CancellationToken).ToTestTableAsync()
            : vm.RunTable(TestContext.CancellationToken);
        Assert.AreEqual(8, result.Count);
        Assert.AreEqual(8, ends);
        Assert.AreEqual(1, events.Count(item => item.IsFinal));
        Assert.IsTrue(events[^1].IsFinal);
        Assert.AreEqual(32L, events[^1].QueryRowsProcessed);
        Assert.AreEqual(8, endsAtCompletion);
        CollectionAssert.AreEquivalent(
            new long?[] { 8, 24 },
            events
                .Where(item => !item.IsFinal)
                .GroupBy(item => item.SourceContextId)
                .Select(group => group.Last().SourceRowsProcessed)
                .ToArray()
        );
    }

    [TestMethod]
    public void CompiledQuery_ReportsConsumedSourceRowsAndFinalSnapshot()
    {
        var query = "select Name from #A.Entities()";
        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            ["#A"] = [new BasicEntity("001"), new BasicEntity("002"), new BasicEntity("003")],
        };
        var snapshots = new List<QueryProgressEventArgs>();
        var telemetryOrder = new List<string>();
        var vm = CreateAndRunVirtualMachine(query, sources);
        vm.QueryProgress += (_, args) =>
        {
            snapshots.Add(args);
            telemetryOrder.Add(args.IsFinal ? "progress-final" : "progress");
        };
        vm.PhaseChanged += (_, args) => telemetryOrder.Add($"phase-{args.Phase}");

        var table = vm.RunTable(
            new QueryProgressOptions { RowsPerUpdate = 1, MinimumInterval = System.TimeSpan.FromDays(1) }
        );

        Assert.AreEqual(3, table.Count);
        Assert.IsTrue(snapshots.Count >= 1);
        Assert.IsTrue(snapshots[^1].IsFinal);
        Assert.AreEqual(3, snapshots[^1].QueryRowsProcessed);
        Assert.IsNull(snapshots[^1].SourceContextId);
        Assert.IsTrue(snapshots.Exists(static snapshot => snapshot.SourceContextId != null));
        Assert.IsLessThan(telemetryOrder.IndexOf("phase-End"), telemetryOrder.IndexOf("progress-final"));
    }

    [TestMethod]
    public void CompiledQuery_ReportsConsumedRowsFromQueryScopedSourceChunks()
    {
        var snapshots = new List<QueryProgressEventArgs>();
        var query = InstanceCreator.CompileForExecution(
            "select Id from #wildcard.rows() a",
            "QueryProgress_QueryScoped",
            new ProjectionSensitiveWildcardSchemaProvider(
                new ProjectionSensitiveWildcardRecorder(),
                queryScopedRowsEnabled: true
            ),
            new TestsLoggerResolver()
        );
        query.QueryProgress += (_, args) => snapshots.Add(args);

        using var table = query.RunTable(
            new QueryProgressOptions { RowsPerUpdate = 1, MinimumInterval = System.TimeSpan.FromDays(1) }
        );

        Assert.AreEqual(1, table.Count);
        Assert.IsTrue(
            snapshots.Any(static snapshot => snapshot.SourceContextId != null && snapshot.SourceRowsProcessed == 1)
        );
        Assert.IsTrue(snapshots[^1].IsFinal);
        Assert.AreEqual(1, snapshots[^1].QueryRowsProcessed);
    }

    [TestMethod]
    public async Task CompiledQueryAsync_ReportsFinalProgressWithPerRunOptions()
    {
        var snapshots = new List<QueryProgressEventArgs>();
        var query = InstanceCreator.CompileForExecution(
            "select Id from #wildcard.rows() a",
            "QueryProgress_Async",
            new ProjectionSensitiveWildcardSchemaProvider(
                new ProjectionSensitiveWildcardRecorder(),
                queryScopedRowsEnabled: true
            ),
            new TestsLoggerResolver()
        );
        query.QueryProgress += (_, args) => snapshots.Add(args);

        using var table = await query
            .RunAsync(new QueryProgressOptions { RowsPerUpdate = 1, MinimumInterval = System.TimeSpan.FromDays(1) })
            .ToTestTableAsync();

        Assert.AreEqual(1, table.Count);
        Assert.IsTrue(snapshots.Count > 0);
        Assert.IsTrue(snapshots[^1].IsFinal);
        Assert.AreEqual(1, snapshots[^1].QueryRowsProcessed);
    }
}
