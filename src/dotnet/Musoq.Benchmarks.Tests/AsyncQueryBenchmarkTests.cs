using BenchmarkDotNet.Engines;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Benchmarks.Scenarios;
using Musoq.Schema;
using Musoq.Schema.DataSources;

namespace Musoq.Benchmarks.Tests;

[TestClass]
public sealed class AsyncQueryBenchmarkTests
{
    [TestMethod]
    public void AsynchronousCasesRequireExplicitLocalSelection()
    {
        RowSource<FixtureRow> source = new FixtureRows([]);
        Assert.IsFalse(
            source is IAsyncRowSource<FixtureRow>,
            "Update the sourceRead metadata for native async fixtures."
        );
        var local = CampaignCases.Create(new CampaignOptions(Filter: "*-StreamAsync-*"), Path.GetTempPath());
        Assert.HasCount(33, local);
        Assert.IsTrue(
            local.All(item =>
                item.Definition.ResultApi == "StreamAsync"
                && item.Definition.Arguments!["sourceRead"] == "synchronous-fallback"
            )
        );
        var official = CampaignCases.CreateComplete(new CampaignOptions(Mode: "Official"), Path.GetTempPath());
        Assert.IsFalse(official.Any(item => item.Definition.ResultApi == "StreamAsync"));
    }

    [TestMethod]
    [DataRow("BQ_Project", 1000)]
    [DataRow("BQ_Filter1", 10)]
    [DataRow("B01_Scan", 1000)]
    [DataRow("B14_Group", 4)]
    [DataRow("B16_RowsFrame", 1000)]
    public async Task AsyncReadsMatchSynchronousResults(string id, int expected)
    {
        var scenario = ScenarioCatalog.Get(id);
        var benchmark = new AsyncQueryBenchmark();
        benchmark.Prepare(scenario, 1000);
        try
        {
            var sync = benchmark.ReadRows().Select(ResultAssertions.Values).ToArray();
            var asyncRows = new List<object?[]>();
            await foreach (var row in benchmark.ReadAsync())
                asyncRows.Add(ResultAssertions.Values(row));
            ResultAssertions.Rows(sync, asyncRows.ToArray(), scenario.Ordered, id);
            Assert.AreEqual((long)expected, await benchmark.Execute());
        }
        finally
        {
            benchmark.Cleanup();
        }
        if (!PreviewBenchmark.Workloads.Contains(id))
            return;

        foreach (
            var preview in new AsyncQueryBenchmark[] { new AsyncFirstRowBenchmark(), new AsyncFirstHundredBenchmark() }
        )
        {
            preview.Prepare(scenario, 1000);
            try
            {
                var limit = preview is AsyncFirstRowBenchmark ? 1 : 100;
                Assert.AreEqual((long)Math.Min(expected, limit), await preview.Execute());
            }
            finally
            {
                preview.Cleanup();
            }
        }
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task DisposalIsAwaitedOnEarlyStopAndFailure(bool cancel)
    {
        var benchmark = new AsyncQueryBenchmark();
        benchmark.Prepare(ScenarioCatalog.Get("BQ_Project"), 4);
        try
        {
            var disposed = 0;
            async IAsyncEnumerable<IReadOnlyRow> Source()
            {
                try
                {
                    yield return benchmark.ReadRows().First();
                    if (cancel)
                        throw new OperationCanceledException();
                    throw new InvalidOperationException();
                }
                finally
                {
                    await Task.Yield();
                    disposed++;
                }
            }

            Assert.AreEqual(1L, await AsyncQueryBenchmark.Consume(Source(), 1, new Consumer()));
            Assert.AreEqual(1, disposed);
            if (cancel)
                await Assert.ThrowsAsync<OperationCanceledException>(() =>
                    AsyncQueryBenchmark.Consume(Source(), 100, new Consumer())
                );
            else
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    AsyncQueryBenchmark.Consume(Source(), 100, new Consumer())
                );
            Assert.AreEqual(2, disposed);
        }
        finally
        {
            benchmark.Cleanup();
        }
    }
}
