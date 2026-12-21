using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Schema.Basic;
using Musoq.Plugins;
using Musoq.Schema;
using Musoq.Schema.DataSources;
using Musoq.Schema.Managers;

namespace Musoq.Evaluator.Tests;

public enum SeverityCode
{
    Low = 1,
    Alias = Low,
    High = 2,
}

public sealed record GroupEvent(int? Code, int? Reading = null, SeverityCode Severity = SeverityCode.Low);

[global::Musoq.Tests.Common.CultureTestClass]
public sealed class DenseGroupTests : BasicEntityTestBase
{
    private const string Sql = "select r.Code as K, Count(1) as N from #bench.items() r group by r.Code";

    [TestMethod]
    [DataRow(Sql, true)]
    [DataRow("select r.Severity, Count(1) from #bench.items() r group by r.Severity", true)]
    [DataRow("select r.Code, Count(r.Reading) from #bench.items() r group by r.Code", true)]
    [DataRow("select r.Code, Sum(r.Reading) from #bench.items() r group by r.Code", false)]
    [DataRow("select Count(1) from #bench.items() r", false)]
    public void SelectionUsesOnlyGroupedCounts(string sql, bool dense)
    {
        var code = InstanceCreator
            .CompileForInspection(
                sql,
                Guid.NewGuid().ToString(),
                new Source([]),
                LoggerResolver,
                TestCompilationOptions
            )
            .GeneratedCSharpCode;
        Assert.AreEqual(dense, code.Contains("DenseGroupMap", StringComparison.Ordinal));
        if (dense)
            Assert.Contains("checked(", code);
    }

    [TestMethod]
    public void CountsPresentKeysIncludingNullAndGroupsWithNoReadings()
    {
        GroupEvent[] rows = [new(2, 1), new(0), new(2), new(null, 4), new(7), new(null)];
        Check(rows, false);
        Check(rows, true);
        Check([], false);
    }

    [TestMethod]
    public void SparseKeysAfterSkewedChunks_AreAccumulatedExactlyOnce()
    {
        GroupEvent[] rows =
        [
            .. Enumerable.Repeat(new GroupEvent(-1), 4000),
            new(-16),
            new(111),
            new(112),
            new(-17),
            new(int.MinValue),
            new(int.MaxValue),
            new(-1),
            new(int.MinValue),
        ];
        Check(rows, false);
    }

    [TestMethod]
    public void DuplicateEnumNamesShareOneGroup()
    {
        var source = new Source([new(1), new(2, null, SeverityCode.Alias), new(3, null, SeverityCode.High)]);
        using var query = InstanceCreator.CompileForExecution(
            "select r.Severity, Count(1) from #bench.items() r group by r.Severity order by Count(1) desc",
            Guid.NewGuid().ToString(),
            source,
            LoggerResolver,
            TestCompilationOptions
        );
        var actual = query.Run().Select(r => ((SeverityCode)r.GetValue<int>(0), r.GetValue<long>(1))).ToArray();
        CollectionAssert.AreEqual(new[] { (SeverityCode.Low, 2L), (SeverityCode.High, 1L) }, actual);
    }

    private void Check(GroupEvent[] rows, bool nullable)
    {
        var source = new Source(rows);
        var sql = nullable ? Sql.Replace("Count(1)", "Count(r.Reading)", StringComparison.Ordinal) : Sql;
        using var query = InstanceCreator.CompileForExecution(
            sql,
            Guid.NewGuid().ToString(),
            source,
            LoggerResolver,
            TestCompilationOptions
        );
        using var cancel = new CancellationTokenSource();
        cancel.Cancel();
        Assert.Throws<OperationCanceledException>(() => query.Run(cancel.Token).ToArray());
        var expected = rows.GroupBy(x => x.Code)
            .Select(g => (g.Key, g.LongCount(r => !nullable || r.Reading.HasValue)))
            .ToArray();
        for (int i = 0; i < 2; i++)
        {
            var opens = source.Opens;
            var actual = query.Run().Select(r => (r.GetValue<int?>(0), r.GetValue<long>(1))).ToArray();
            CollectionAssert.AreEquivalent(expected, actual);
            Assert.AreEqual(opens + 1, source.Opens);
        }
    }

    private sealed class Source(GroupEvent[] rows) : SchemaBase("bench", Library()), ISchemaProvider, ISchemaTable
    {
        public int Opens { get; private set; }

        public ISchema GetSchema(string name) => this;

        public ISchemaColumn[] Columns { get; } =
        [
            new SchemaColumn("Code", 0, typeof(int?)),
            new SchemaColumn("Reading", 1, typeof(int?)),
            new SchemaColumn("Severity", 2, typeof(SeverityCode)),
        ];
        public SchemaTableMetadata Metadata { get; } = new(typeof(GroupEvent));

        public ISchemaColumn? GetColumnByName(string name) => Columns.SingleOrDefault(c => c.ColumnName == name);

        public ISchemaColumn[] GetColumnsByName(string name) => Columns.Where(c => c.ColumnName == name).ToArray();

        public override ISchemaTable GetTableByName(
            string name,
            SourceMetadataContext context,
            params object?[] parameters
        ) => this;

        public override RowSource<T> GetRowSource<T, TArguments>(
            string name,
            SourceExecutionContext context,
            TArguments arguments
        )
        {
            Opens++;
            return EnsureSourceType<T, GroupEvent>(name, new Events(rows));
        }

        private sealed class Events(GroupEvent[] rows) : RowSource<GroupEvent>
        {
            private bool _started;
            public override IEnumerable<IReadOnlyList<GroupEvent>> Chunks
            {
                get
                {
                    Assert.IsFalse(_started);
                    _started = true;
                    foreach (var chunk in rows.Chunk(31))
                        yield return chunk;
                }
            }
        }

        private static MethodsAggregator Library()
        {
            var methods = new MethodsManager();
            methods.RegisterLibraries(new LibraryBase());
            return new MethodsAggregator(methods);
        }
    }
}
