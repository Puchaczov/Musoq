using System;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Schema;
using Musoq.Schema.DataSources;

namespace Musoq.Evaluator.Tests;

public sealed record PageEntry(int Id, int? Score, string? Label)
{
    public int Reads { get; private set; }
    public string? Text
    {
        get
        {
            Reads++;
            return Label;
        }
    }
    public string? Unstable => Text;
    public string? Throwing => Id == 0 ? throw new InvalidOperationException("loser") : Label;
}

[global::Musoq.Tests.Common.CultureTestClass]
public sealed class DeferredPageTests : BasicEntityTestBase
{
    private const string Page =
        "select r.Id, r.ToUpperInvariant(r.Text) as Payload from #bench.items() r order by r.Score desc, r.Id asc";

    private sealed class Source(PageEntry[] rows)
        : SinglePassSource<PageEntry>(
            rows,
            new SchemaColumn("Id", 0, typeof(int)),
            new SchemaColumn("Score", 1, typeof(int?)),
            new SchemaColumn("Text", 2, typeof(string)),
            new SchemaColumn("Unstable", 3, typeof(string), ColumnStability.Volatile),
            new SchemaColumn("Throwing", 4, typeof(string))
        );

    private static PageEntry[] Rows() =>
        Enumerable
            .Range(0, 104)
            .Reverse()
            .Select(i => new PageEntry(i, i % 9 == 0 ? null : i % 5, i % 13 == 0 ? null : $"row-{i}"))
            .ToArray();

    [TestMethod]
    [DataRow(" take 10", 0, 10)]
    [DataRow(" skip 20 take 10", 20, 10)]
    [DataRow(" skip 104 take 10", 104, 10)]
    [DataRow(" take 0", 0, 0)]
    [DataRow(" take 50000", 0, 50000)]
    public void TiesNullsAndOffsetsMatchFullSort(string suffix, int skip, int take)
    {
        var rows = Rows();
        var provider = new Source(rows);
        using var query = InstanceCreator.CompileForExecution(
            Page + suffix,
            Guid.NewGuid().ToString(),
            provider,
            LoggerResolver,
            TestCompilationOptions
        );
        var actual = query.Run().Select(r => (r.GetValue<int>(0), r.GetValue<string>(1))).ToArray();
        var expected = rows.OrderByDescending(r => r.Score)
            .ThenBy(r => r.Id)
            .Skip(skip)
            .Take(take)
            .Select(r => (r.Id, r.Label?.ToUpperInvariant()))
            .ToArray();
        CollectionAssert.AreEqual(expected, actual);
        if (take > 0)
        {
            Assert.AreEqual(1, provider.Opens);
            Assert.AreEqual(1, provider.Disposals);
            Assert.IsTrue(rows.All(r => r.Reads == 1));
        }
    }

    [TestMethod]
    [DataRow(Page + " take 10", true)]
    [DataRow(Page + " skip 20 take 10", true)]
    [DataRow(Page, false)]
    [DataRow(
        "select r.Id,r.ToUpperInvariant(r.Unstable) as Payload from #bench.items() r order by r.Score take 10",
        false
    )]
    [DataRow(
        "select r.Id,r.ToUpperInvariant(r.Text) as Payload from #bench.items() r order by r.ToUpperInvariant(r.Text) take 10",
        false
    )]
    [DataRow(
        "select distinct r.Id,r.ToUpperInvariant(r.Text) as Payload from #bench.items() r order by r.Id take 10",
        false
    )]
    [DataRow(
        "select r.Id,r.ToUpperInvariant(r.Text) as Payload from #bench.items() r where r.ToUpperInvariant(r.Text) <> 'X' order by r.Score take 10",
        false
    )]
    public void OnlyOutputCasingMovesToPageLoop(string sql, bool deferred)
    {
        var inspection = InstanceCreator.CompileForInspection(
            sql,
            Guid.NewGuid().ToString(),
            new Source(Rows()),
            LoggerResolver,
            TestCompilationOptions
        );
        Assert.AreEqual(
            deferred,
            inspection.GeneratedCSharpCode.Contains("ToUpperInvariant(pageRecord.", StringComparison.Ordinal)
        );
    }

    [TestMethod]
    public void CancellationAndEarlyDisposalReleaseInput()
    {
        using var cancel = new CancellationTokenSource();
        var source = new Source(Rows()) { OnChunk = cancel.Cancel };
        using var query = InstanceCreator.CompileForExecution(
            Page + " take 10",
            Guid.NewGuid().ToString(),
            source,
            LoggerResolver,
            TestCompilationOptions
        );
        Assert.Throws<OperationCanceledException>(() => query.Run(cancel.Token).ToArray());
        using (var reader = query.Run().GetEnumerator())
            Assert.IsTrue(reader.MoveNext());
        Assert.AreEqual(2, source.Disposals);
    }

    [TestMethod]
    public void MultipleCaseConversionsUseTheSelectedRecord()
    {
        var rows = Rows();
        using var query = InstanceCreator.CompileForExecution(
            "select r.ToLowerInvariant(r.Text) as L, r.ToUpperInvariant(r.Text) as U from #bench.items() r order by r.Id asc skip 1 take 1",
            Guid.NewGuid().ToString(),
            new Source(rows),
            LoggerResolver,
            TestCompilationOptions
        );
        var row = query.Run().Single();
        Assert.AreEqual("row-1", row.GetValue<string>(0));
        Assert.AreEqual("ROW-1", row.GetValue<string>(1));
    }

    [TestMethod]
    public void LosingGetterStillThrows()
    {
        using var query = InstanceCreator.CompileForExecution(
            Page.Replace("r.Text", "r.Throwing", StringComparison.Ordinal) + " take 1",
            Guid.NewGuid().ToString(),
            new Source(Rows()),
            LoggerResolver,
            TestCompilationOptions
        );
        var error = Assert.Throws<InvalidOperationException>(() => query.Run().ToArray());
        Assert.Contains("loser", error.ToString());
    }
}
