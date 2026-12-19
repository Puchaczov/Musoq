using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Runtime;

namespace Musoq.Evaluator.Tests;

[global::Musoq.Tests.Common.CultureTestClass]
public sealed class ProfiledQueryPipelineIntegrationTests : BasicEntityTestBase
{
    [TestMethod]
    [DataRow(QueryInstrumentationMode.Full)]
    [DataRow(QueryInstrumentationMode.SourceBoundaries)]
    public void CorrelatedAggregateShouldRunThroughBothEntryPointsOfAProfiledQuery(QueryInstrumentationMode mode)
    {
        const string query =
            "select o.K,(select Count(*) from values {(K:1),(K:2),(K:2),(K:null)} i "
            + "where i.K<=o.K) as P from values {(K:1),(K:2),(K:2),(K:null)} o";
        using var compiled = CreateAndRunVirtualMachine(
            query,
            CreateSingleSource(),
            TestCompilationOptions.WithInstrumentationMode(mode)
        );
        using var regular = compiled.RunTable(TestContext.CancellationToken);
        using var profiled = compiled.RunWithProfile(TestContext.CancellationToken).Rows.ToTestTable();

        TableMaterializationTestHelper.AssertRowsUnordered(regular, [1, 1L], [2, 3L], [2, 3L], [null, 0L]);
        TableMaterializationTestHelper.AssertRowsUnordered(profiled, [1, 1L], [2, 3L], [2, 3L], [null, 0L]);
    }

    [TestMethod]
    public void RunWithProfile_WhenSimpleSelectStreamsFinalShapes_ShouldMaterializeRowsAndRecordProfile()
    {
        const string query = "select Name, Population from #A.Entities() where Population > 0";
        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [
                    new BasicEntity { Name = "A", Population = 10 },
                    new BasicEntity { Name = "B", Population = 0 },
                    new BasicEntity { Name = "C", Population = 20 },
                ]
            },
        };
        var vm = CreateAndRunVirtualMachine(
            query,
            sources,
            TestCompilationOptions.WithInstrumentationMode(QueryInstrumentationMode.Full)
        );

        var profileResult = vm.RunWithProfile(CancellationToken.None);

        using var table = profileResult.Rows.ToTestTable();
        Assert.AreEqual(2, table.Count);
        Assert.AreEqual("A", table[0].ReadValue(0));
        Assert.AreEqual(10m, table[0].ReadValue(1));
        Assert.AreEqual("C", table[1].ReadValue(0));
        Assert.AreEqual(20m, table[1].ReadValue(1));

        var source = profileResult.Profile.Sources.Single();
        Assert.AreEqual(3, source.RowsRead);

        var appendShape = profileResult.Profile.Operators.Single(operation => operation.Name == "AppendShape");
        Assert.AreEqual(2, appendShape.OutputRows);
        Assert.AreEqual(0, appendShape.ExceptionCount);
    }

    [TestMethod]
    public void RunWithProfile_WithPerRunQueryProgressOptions_ShouldPublishFinalSnapshot()
    {
        const string query = "select Name, Population from #A.Entities() where Population > 0";
        var sources = new Dictionary<string, IEnumerable<BasicEntity>>
        {
            {
                "#A",
                [new BasicEntity { Name = "A", Population = 10 }, new BasicEntity { Name = "B", Population = 20 }]
            },
        };
        var vm = CreateAndRunVirtualMachine(
            query,
            sources,
            TestCompilationOptions.WithInstrumentationMode(QueryInstrumentationMode.Full)
        );
        var snapshots = new List<QueryProgressEventArgs>();
        vm.QueryProgress += (_, args) => snapshots.Add(args);

        var profileResult = vm.RunWithProfile(
            new QueryProgressOptions { RowsPerUpdate = 1, MinimumInterval = TimeSpan.FromDays(1) }
        );

        Assert.AreEqual(2, System.Linq.Enumerable.Count(profileResult.Rows));
        Assert.IsTrue(snapshots.Count > 0);
        Assert.IsTrue(snapshots[^1].IsFinal);
        Assert.AreEqual(2, snapshots[^1].QueryRowsProcessed);
    }
}
