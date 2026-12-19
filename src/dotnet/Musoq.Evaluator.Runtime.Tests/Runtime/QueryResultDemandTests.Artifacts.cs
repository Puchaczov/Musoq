using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Components;

namespace Musoq.Evaluator.Tests.Runtime;

public sealed partial class QueryResultDemandTests
{
    [TestMethod]
    public void LoadedParallelQueriesReadOnlyTheRequestedPrefix()
    {
        const string sql = "select ToUpper(Label) as Label from #schema.rows()";
        var source = new StoredSource();
        var provider = Provider(source, SourceExecutionPermissions.ConcurrentRowProcessing);
        var log = new TestsLoggerResolver();
        var options = new CompilationOptions(
            ParallelizationMode.Full,
            usePrimitiveTypeValidation: false,
            maxDegreeOfParallelismOverride: 2
        );
        var ordinaryArtifact = InstanceCreator
            .CompileArtifactWithDiagnostics(sql, Guid.NewGuid().ToString(), provider, log, options)
            .Artifact;
        Assert.IsNotNull(ordinaryArtifact);
        var typedArtifact = InstanceCreator.CompileForTypedArtifact<ProjectedLabel>(
            sql,
            Guid.NewGuid().ToString(),
            provider,
            log,
            options
        );
        using var ordinary = InstanceCreator
            .CreateExecutableFromArtifactWithDiagnostics(sql, ordinaryArtifact, provider, log, options)
            .CompiledQuery;
        Assert.IsNotNull(ordinary);
        var typed = InstanceCreator.LoadTypedArtifact<ProjectedLabel>(typedArtifact, provider, log);

        var labels = ordinary.Run().Take(128).Select(row => row.GetValue<string>(0)).ToArray();
        Assert.AreEqual(128, source.Reads);
        var typedLabels = typed.Run().Take(128).Select(row => row.Label).ToArray();
        Assert.AreEqual(256, source.Reads);
        CollectionAssert.AreEqual(labels, typedLabels);
    }

    [TestMethod]
    public async Task LoadedArtifacts_StopAfterFirstMatchAndCanRunAgain()
    {
        var source = new ObservedSource(failAfterFirstChunk: true);
        var provider = Provider(source);
        var log = new TestsLoggerResolver();
        var options = new CompilationOptions(ParallelizationMode.None);
        var ordinaryArtifact = InstanceCreator
            .CompileArtifactWithDiagnostics(Sql, Guid.NewGuid().ToString(), provider, log, options)
            .Artifact;
        Assert.IsNotNull(ordinaryArtifact);
        var typedArtifact = InstanceCreator.CompileForTypedArtifact<ProjectedId>(
            Sql,
            Guid.NewGuid().ToString(),
            provider,
            log,
            options
        );

        using var ordinary = InstanceCreator
            .CreateExecutableFromArtifactWithDiagnostics(Sql, ordinaryArtifact, provider, log, options)
            .CompiledQuery;
        Assert.IsNotNull(ordinary);
        var typed = InstanceCreator.LoadTypedArtifact<ProjectedId>(typedArtifact, provider, log);
        var first = ordinary.Run();
        var second = typed.Run();
        Assert.AreEqual("Id", first.Columns.Single().ColumnName);
        Assert.AreEqual("Id", second.Columns.Single().ColumnName);
        Assert.AreEqual(0, source.Opened);
        Assert.AreEqual(7, first.First().GetValue<int>(0));
        Assert.AreEqual(7, second.First().Id);
        Assert.AreEqual(2, source.Closed);

        await using (var rows = ordinary.RunAsync().GetAsyncEnumerator())
        {
            Assert.IsTrue(await rows.MoveNextAsync());
            Assert.AreEqual(7, rows.Current.GetValue<int>(0));
        }
        await using (var rows = typed.RunAsync().GetAsyncEnumerator())
        {
            Assert.IsTrue(await rows.MoveNextAsync());
            Assert.AreEqual(7, rows.Current.Id);
        }
        Assert.AreEqual(4, source.Opened);
        Assert.AreEqual(4, source.ChunksRequested);
        Assert.AreEqual(4, source.Closed);
    }
}
