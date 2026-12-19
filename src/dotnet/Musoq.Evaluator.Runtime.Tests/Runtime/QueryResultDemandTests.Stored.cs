using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Components;
using Musoq.Schema;
using Musoq.Schema.DataSources;

namespace Musoq.Evaluator.Tests.Runtime;

public sealed partial class QueryResultDemandTests
{
    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void StoredProjectionReadsOnlyAfterDemand(bool parallel)
    {
        var source = new StoredSource();
        using var query = InstanceCreator.CompileForExecution(
            "select ToUpper(Label) as Label from #schema.rows()",
            Guid.NewGuid().ToString(),
            Provider(source, SourceExecutionPermissions.ConcurrentRowProcessing),
            new TestsLoggerResolver(),
            new CompilationOptions(
                parallel ? ParallelizationMode.Full : ParallelizationMode.None,
                usePrimitiveTypeValidation: false,
                maxDegreeOfParallelismOverride: 2
            )
        );
        var result = query.Run();
        using var reader = result.GetEnumerator();
        Assert.AreEqual(0, source.Reads);
        Assert.IsTrue(reader.MoveNext());
        Assert.AreEqual("ZERO", reader.Current.GetValue<string>(0));
        Assert.AreEqual(1, source.Reads);
        Assert.IsTrue(reader.MoveNext());
        Assert.AreEqual("OTHER", reader.Current.GetValue<string>(0));
        Assert.IsGreaterThanOrEqualTo(2, source.Reads);
        Assert.IsLessThanOrEqualTo(parallel ? 1 + 2 * 512 : 2, source.Reads);
    }

    [TestMethod]
    [DataRow(2)]
    [DataRow(24)]
    public void StoredParallelProjectionBoundsReadAheadAfterTheInitialPrefix(int workers)
    {
        var source = new StoredSource();
        using var rows = Musoq
            .Runtime.Helpers.TypedProjectionRows.ProjectChunkedValuesParallel(
                source.Chunks,
                workers,
                static _ => true,
                static row => row.Id,
                CancellationToken.None
            )
            .GetEnumerator();
        for (var index = 0; index <= 8193; index++)
        {
            Assert.IsTrue(rows.MoveNext());
            Assert.AreEqual(index, rows.Current);
            if (index == 1)
                Assert.IsLessThanOrEqualTo(1 + Math.Min(8, workers) * 512, source.Reads);
            if (index is 4097 or 8193)
                Assert.IsLessThanOrEqualTo(index + workers * 2048, source.Reads);
        }
    }

    public readonly record struct ProjectedLabel(string Label);

    [TestMethod]
    public void TypedParallelProjectionBoundsReadAheadOnIndexedStorage()
    {
        var source = new StoredSource();
        var query = InstanceCreator.CompileForTypedExecution<ProjectedLabel>(
            "select ToUpper(Label) as Label from #schema.rows()",
            Guid.NewGuid().ToString(),
            Provider(source, SourceExecutionPermissions.ConcurrentRowProcessing),
            new TestsLoggerResolver(),
            new CompilationOptions(
                ParallelizationMode.Full,
                usePrimitiveTypeValidation: false,
                maxDegreeOfParallelismOverride: 2
            )
        );
        using var rows = query.Run().GetEnumerator();
        Assert.AreEqual(0, source.Reads);
        Assert.IsTrue(rows.MoveNext());
        Assert.AreEqual("ZERO", rows.Current.Label);
        Assert.AreEqual(1, source.Reads);
        Assert.IsTrue(rows.MoveNext());
        Assert.AreEqual("OTHER", rows.Current.Label);
        Assert.IsLessThanOrEqualTo(1 + 2 * 512, source.Reads);
    }

    [TestMethod]
    public void OversizedStoredChunkStopsAtFirstMatchingRowForBothSerialBindings()
    {
        var source = new StoredSource();
        using var dynamicQuery = CompileStream(Sql, source);
        var typed = CompileTyped(source);
        Assert.AreEqual(1, dynamicQuery.Run().First().GetValue<int>(0));
        Assert.AreEqual(2, source.Reads);
        Assert.AreEqual(1, typed.Run().First().Id);
        Assert.AreEqual(4, source.Reads);
    }

    private sealed class StoredSource : RowSource<Input>
    {
        private readonly StoredChunk _chunk = new();
        public int Reads => _chunk.Reads;
        public override IEnumerable<IReadOnlyList<Input>> Chunks => new IReadOnlyList<Input>[] { _chunk };
    }

    private sealed class StoredChunk : IReadOnlyList<Input>
    {
        public const int Size = 32_768;
        private int _reads;
        public int Reads => Volatile.Read(ref _reads);
        public int Count => Size;

        public Input this[int index]
        {
            get
            {
                ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)index, (uint)Count);
                Interlocked.Increment(ref _reads);
                return new Input(index);
            }
        }

        public IEnumerator<Input> GetEnumerator()
        {
            for (var i = 0; i < Count; i++)
                yield return this[i];
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
