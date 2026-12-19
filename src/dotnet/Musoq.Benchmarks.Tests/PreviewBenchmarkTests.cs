using BenchmarkDotNet.Engines;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Benchmarks.Scenarios;
using Musoq.Schema;

namespace Musoq.Benchmarks.Tests;

[TestClass]
public sealed class PreviewBenchmarkTests
{
    [TestMethod]
    public void OfficialPreviewsKeepTheOriginalSqlAndSizes()
    {
        var cases = CampaignCases.CreateComplete(new CampaignOptions(Mode: "Official"), Path.GetTempPath());
        var previews = cases
            .Select(item => item.Definition)
            .Where(item => item.Phase is "first-row" or "first-100")
            .ToArray();
        Assert.HasCount(18, previews);
        foreach (var id in new[] { "BQ_Project", "BQ_Filter1", "B01_Scan" })
        foreach (var size in BenchmarkInputSizes.Standard)
        foreach (var phase in new[] { "first-row", "first-100" })
        {
            var preview = previews.Single(item =>
                item.ScenarioId == id && item.InputCount == size && item.Phase == phase
            );
            Assert.AreEqual("Stream", preview.ResultApi);
            Assert.AreEqual(ScenarioCatalog.Get(id).Sql, preview.Sql);
            Assert.AreEqual(phase == "first-row" ? "1" : "100", preview.Arguments!["rowLimit"]);
            Assert.AreEqual(
                phase == "first-row" ? "1"
                    : id == "BQ_Filter1" && size == 1000 ? "10"
                    : "100",
                preview.Arguments["expectedRows"]
            );
        }
    }

    [TestMethod]
    [DataRow("BQ_Project", 100)]
    [DataRow("BQ_Filter1", 10)]
    [DataRow("B01_Scan", 100)]
    public void TimedMethodsOpenFreshReadersAndStopAtTheRequestedLimit(string id, int expected)
    {
        var scenario = ScenarioCatalog.Get(id);
        foreach (
            var (benchmark, count) in new (PreviewBenchmark, long)[]
            {
                (new FirstRowBenchmark(), 1),
                (new FirstHundredBenchmark(), expected),
            }
        )
        {
            benchmark.Prepare(scenario, 1000);
            try
            {
                Assert.AreEqual(count, benchmark.Execute());
                Assert.AreEqual(count, benchmark.Execute());
            }
            finally
            {
                benchmark.Cleanup();
            }
        }
    }

    [TestMethod]
    [DataRow(0, 100)]
    [DataRow(1, 1)]
    [DataRow(10, 100)]
    [DataRow(100, 100)]
    public void PartialReadsVisitEachRowAndDisposeWithoutProbingPastTheLimit(int available, int limit)
    {
        var closed = 0;
        var sample = new CountingRow();
        IEnumerable<IReadOnlyRow> Source()
        {
            try
            {
                for (var index = 0; index < available; index++)
                    yield return sample;
                if (available == limit)
                    throw new InvalidOperationException("Read past the requested limit.");
            }
            finally
            {
                closed++;
            }
        }

        Assert.AreEqual((long)available, PreviewBenchmark.Consume(Source(), limit, new Consumer()));
        Assert.AreEqual(available, sample.Visits);
        Assert.AreEqual(1, closed);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void EarlyFailuresDisposeAndPropagate(bool cancel)
    {
        var closed = false;
        IEnumerable<IReadOnlyRow> Source()
        {
            try
            {
                yield return new CountingRow();
                if (cancel)
                    throw new OperationCanceledException();
                throw new InvalidOperationException();
            }
            finally
            {
                closed = true;
            }
        }
        if (cancel)
            Assert.Throws<OperationCanceledException>(() => PreviewBenchmark.Consume(Source(), 100, new Consumer()));
        else
            Assert.Throws<InvalidOperationException>(() => PreviewBenchmark.Consume(Source(), 100, new Consumer()));
        Assert.IsTrue(closed);
    }

    private sealed class CountingRow : IReadOnlyRow
    {
        public int Count => 1;
        public int Visits { get; private set; }

        public T GetValue<T>(int columnIndex) => throw new NotSupportedException();

        public void VisitColumns<TVisitor>(ref TVisitor visitor)
            where TVisitor : IColumnValueVisitor, allows ref struct
        {
            Visits++;
            visitor.Visit(0, Visits);
        }
    }
}
