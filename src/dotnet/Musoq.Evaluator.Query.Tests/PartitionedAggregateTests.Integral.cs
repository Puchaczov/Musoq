using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Schema.Generic;
using Musoq.Plugins;
using Musoq.Runtime.Exceptions;
using Musoq.Schema;
using Musoq.Schema.DataSources;

namespace Musoq.Evaluator.Tests;

public sealed partial class PartitionedAggregateTests
{
    [TestMethod]
    [DataRow("Account % 21", false)]
    [DataRow("ToString(Account % 21)", false)]
    [DataRow("Account % 7, Account % 21", false)]
    [DataRow("Account % 21, Account % 7", true)]
    public void IntegralSumsPreserveKeyRepresentationAndFirstAppearance(string keys, bool decline)
    {
        var ledger = new Ledger(
            [
                [new(-23, 3), new(null, null), new(6, null)],
                [new(-2, 5), new(null, -7)],
            ],
            decline
        );
        var sql = $"select {keys}, Sum(Change) from #schema.entries() group by {keys}";
        var plan = InstanceCreator.CompileForInspection(sql, "inspect", ledger.Provider(), _logger, Options);
        Assert.Contains("IndexedIntegralSum", plan.ExecutionPlanText);
        using var query = InstanceCreator.CompileForExecution(sql, "execute", ledger.Provider(), _logger, Options);
        using var table = query.RunTable(TestContext.CancellationToken);
        var rows = table.ToArray();
        Assert.HasCount(3, rows);
        var last = keys.Contains(',') ? 2 : 1;
        Assert.AreEqual(8L, rows[0].GetValue<long?>(last));
        Assert.AreEqual(-7L, rows[1].GetValue<long?>(last));
        Assert.IsNull(rows[2].GetValue<long?>(last));
        if (keys.StartsWith("ToString", StringComparison.Ordinal))
        {
            Assert.AreEqual("-2", rows[0].GetValue<string>(0));
            Assert.IsNull(rows[1].GetValue<string>(0));
        }
        else
        {
            Assert.AreEqual(-2L, rows[0].GetValue<long?>(0));
            Assert.IsNull(rows[1].GetValue<long?>(0));
            Assert.AreEqual(6L, rows[2].GetValue<long?>(last - 1));
        }
        Assert.AreEqual(1, ledger.Offers);
        Assert.AreEqual(decline ? 1 : 0, ledger.Enumerations);
    }

    [TestMethod]
    [DataRow("Account % 7, Account % 11")]
    [DataRow("Account % 7, Change % 21")]
    [DataRow("Account % Change")]
    [DataRow("ToString(Account % 7, 'X')")]
    public void IntegralKeyReductionDeclinesIndependentOrCustomKeys(string keys)
    {
        var sql = $"select {keys}, Sum(Change) from #schema.entries() group by {keys}";
        var plan = InstanceCreator.CompileForInspection(sql, "guard", new Ledger([]).Provider(), _logger, Options);
        Assert.DoesNotContain("IndexedIntegralSum", plan.ExecutionPlanText);
    }

    [TestMethod]
    public void IntegralSumsPreserveCheckedAdditionAcrossBlocks()
    {
        var source = new Ledger([
            [new(3, long.MaxValue)],
            [new(10, 1), new(17, -1)],
        ]);
        const string sql = "select Sum(Change) from #schema.entries() group by Account % 7";
        using var query = InstanceCreator.CompileForExecution(sql, "overflow", source.Provider(), _logger, Options);
        var exception = Assert.ThrowsExactly<QueryExecutionException>(() =>
            query.RunTable(TestContext.CancellationToken)
        );
        Assert.IsInstanceOfType<OverflowException>(exception.GetBaseException());
    }

    [TestMethod]
    public void IntegralSumsRebuildMixedKeysUsingTheWidestRemainder()
    {
        var source = new Ledger([
            [new(-17, 3), new(17, 5)],
            [new(-38, 2), new(38, -1)],
        ]);
        const string sql =
            "select ToString(Account % 7), Account % 21, Sum(Change) from #schema.entries() group by ToString(Account % 7), Account % 21";
        using var query = InstanceCreator.CompileForExecution(sql, "mixed", source.Provider(), _logger, Options);
        using var table = query.RunTable(TestContext.CancellationToken);
        var rows = table.ToArray();
        Assert.HasCount(2, rows);
        Assert.AreEqual("-3", rows[0].GetValue<string>(0));
        Assert.AreEqual(-17L, rows[0].GetValue<long?>(1));
        Assert.AreEqual(5L, rows[0].GetValue<long?>(2));
        Assert.AreEqual("3", rows[1].GetValue<string>(0));
        Assert.AreEqual(17L, rows[1].GetValue<long?>(1));
        Assert.AreEqual(4L, rows[1].GetValue<long?>(2));
        Assert.AreEqual(1, source.Offers);
    }

    [TestMethod]
    public void IntegralSumsPreserveSparseKeysAfterPagePromotion()
    {
        var entries = Enumerable.Range(0, 2048).Select(i => new Entry(i, i % 2 == 0 ? i : null)).ToArray();
        var source = new Ledger([entries, [new(3, 5), new(-4, 8), new(400000000, 6), new(null, 9)]]);
        const string sql =
            "select Account % 1000000007, Sum(Change) from #schema.entries() group by Account % 1000000007";
        using var query = InstanceCreator.CompileForExecution(sql, "paged", source.Provider(), _logger, Options);
        using var table = query.RunTable(TestContext.CancellationToken);
        var rows = table.ToArray();
        Assert.HasCount(entries.Length + 3, rows);
        Assert.IsNull(rows[1].GetValue<long?>(1));
        Assert.AreEqual(5L, rows[3].GetValue<long?>(1));
        Assert.AreEqual(2046L, rows[2046].GetValue<long?>(1));
        Assert.AreEqual(-4L, rows[^3].GetValue<long?>(0));
        Assert.AreEqual(400000000L, rows[^2].GetValue<long?>(0));
        Assert.IsNull(rows[^1].GetValue<long?>(0));
        Assert.AreEqual(1, source.Offers);
    }

    public sealed record Entry(long? Account, long? Change);

    private sealed class Ledger(Entry[][] batches, bool decline = false)
        : RowSource<Entry>,
            IPartitionedRowSource<Entry>
    {
        internal int Offers { get; private set; }
        internal int Enumerations { get; private set; }

        internal ISchemaProvider Provider()
        {
            var schema = new GenericSchema<LibraryBase>(
                new Dictionary<string, (ISchemaTable, object)>
                {
                    ["entries"] = (new GenericEntityTable<Entry>(), this),
                },
                executionPermissions: SourceExecutionPermissions.OrderedPartitions
            );
            return new GenericSchemaProvider(new Dictionary<string, ISchema> { ["#schema"] = schema });
        }

        public override IEnumerable<IReadOnlyList<Entry>> Chunks
        {
            get
            {
                Enumerations++;
                foreach (var batch in batches)
                    yield return batch;
            }
        }

        public bool TryConsumePartitions(
            IOrderedPartitionConsumer<Entry> consumer,
            int maximumParallelism,
            CancellationToken token
        )
        {
            Offers++;
            if (decline)
                return false;
            var serial = false;
            foreach (var batch in batches)
            {
                token.ThrowIfCancellationRequested();
                if (!serial)
                {
                    var partition = consumer.CreatePartition();
                    foreach (var item in batch)
                        if (!partition.TryAdd(item))
                            break;
                    serial = !consumer.TryCommit(partition);
                }
                if (serial)
                    foreach (var item in batch)
                        consumer.ConsumeSerial(item);
            }
            return true;
        }
    }
}
