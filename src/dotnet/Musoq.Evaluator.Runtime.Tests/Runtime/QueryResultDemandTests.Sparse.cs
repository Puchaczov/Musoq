using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Components;
using Musoq.Runtime;
using Musoq.Schema;
using Musoq.Schema.DataSources;

namespace Musoq.Evaluator.Tests.Runtime;

public sealed partial class QueryResultDemandTests
{
    [TestMethod]
    [DataRow("r.Id % 100 < 0", new int[] { -101, -1 })]
    [DataRow("r.Id % 100 < 1", new int[] { -101, 0, 100, -1, 100 })]
    [DataRow("r.Optional % 100 < 1", new int[] { 0, 100, -1 })]
    [DataRow("r.Id % 100 < 50", new int[] { -101, 0, 49, 100, -1, 100 })]
    [DataRow("r.Id % 100 < 100", new int[] { -101, 0, 49, 50, 100, 99, -1, 100 })]
    public async Task FilteredReadersRespectNullsSignedRemaindersAndChunkOffsets(string predicate, int[] expected)
    {
        var source = new FilteredRows();
        var sql = "select r.Id as Id from #schema.rows() r where " + predicate;
        using var query = CompileStream(sql, source);
        var typed = InstanceCreator.CompileForTypedExecution<ProjectedId>(
            sql,
            Guid.NewGuid().ToString(),
            Provider(source),
            new TestsLoggerResolver(),
            new CompilationOptions(ParallelizationMode.None)
        );
        CollectionAssert.AreEqual(expected, query.Run().Select(row => row.GetValue<int>(0)).ToArray());
        CollectionAssert.AreEqual(expected, typed.Run().Select(row => row.Id).ToArray());
        var dynamicIds = new List<int>();
        await foreach (var row in query.RunAsync())
            dynamicIds.Add(row.GetValue<int>(0));
        CollectionAssert.AreEqual(expected, dynamicIds);
        var typedIds = new List<int>();
        await foreach (var row in typed.RunAsync())
            typedIds.Add(row.Id);
        CollectionAssert.AreEqual(expected, typedIds);
    }

    [TestMethod]
    public void NoMatchesStillObserveCancellationWithinTheFirstChunk()
    {
        using var cancellation = new CancellationTokenSource();
        var source = new StoredSource(cancellation);
        using var query = CompileStream("select r.Id as Id from #schema.rows() r where r.Id % 100 < 0", source);
        using var rows = query.Run(cancellation.Token).GetEnumerator();
        Assert.Throws<OperationCanceledException>(() => rows.MoveNext());
        Assert.IsTrue(source.Reads is > 0 and <= 1024);
    }

    private sealed class FilteredRows : RowSource<Input>
    {
        public override IEnumerable<IReadOnlyList<Input>> Chunks
        {
            get
            {
                Input[] array = [new(-9), new(-101), new(0, 0), new(49, 49), new(-8)];
                yield return new RowChunk<Input>(array, 1, 3);
                yield return new RowChunk<Input>(array, 4, 0);
                List<Input> list = [new(-7), new(50, 50), new(100, 100), new(99, 99), new(-6)];
                yield return new RowChunk<Input>(list, 1, 3);
                yield return new List<Input> { new(-1, -1), new(100) }.AsReadOnly();
            }
        }
    }
}
