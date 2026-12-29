using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Helpers;
using Musoq.Runtime;
using Musoq.Runtime.Helpers;
using Musoq.Schema.DataSources;
using Musoq.Tests.Common;

namespace Musoq.Evaluator.Tests.Runtime;

[global::Musoq.Tests.Common.CultureTestClass]
public sealed class ProjectionRowsRuntimeTests : MSTestContextTestBase
{
    [TestMethod]
    public void StoredSmallChunks_KeepSparseMatchesWhenABatchBecomesDense()
    {
        var input = Enumerable.Range(0, 24576).ToArray();
        IReadOnlyList<int>[] chunks = input
            .Chunk(32)
            .SelectMany((part, index) => index % 3 == 0 ? new[] { Array.Empty<int>(), part } : new[] { part })
            .ToArray();

        static bool Include(int value) => value % 512 is 31 or >= 256;
        var actual = TypedProjectionRows
            .ProjectChunkedValuesParallel<int, int>(
                chunks,
                4,
                Include,
                static value => value + 5,
                TestContext.CancellationToken
            )
            .ToArray();

        CollectionAssert.AreEqual(input.Where(Include).Select(value => value + 5).ToArray(), actual);
    }

    [TestMethod]
    public void StoredSmallChunks_DeliverAllAcceptedValuesBeforeALateFailure()
    {
        var error = new InvalidOperationException("projection failed");
        IReadOnlyList<int>[] chunks = Enumerable.Range(0, 12288).Chunk(32).ToArray();
        var rows = TypedProjectionRows.ProjectChunkedOptionalValuesParallel<int, string>(
            chunks,
            4,
            value =>
                value == 4482 ? throw error
                : value % 31 == 0 ? value.ToString(System.Globalization.CultureInfo.InvariantCulture)
                : null!,
            TestContext.CancellationToken
        );
        var actual = new List<string>();

        Assert.AreSame(error, Assert.Throws<InvalidOperationException>(() => actual.AddRange(rows)));
        CollectionAssert.AreEqual(
            Enumerable
                .Range(0, 4482)
                .Where(value => value % 31 == 0)
                .Select(value => value.ToString(System.Globalization.CultureInfo.InvariantCulture))
                .ToArray(),
            actual
        );
    }

    private sealed class ObservedChunk(int start) : IReadOnlyList<int>
    {
        private int _accessed;
        public bool Accessed => Volatile.Read(ref _accessed) != 0;
        public int Count
        {
            get
            {
                Volatile.Write(ref _accessed, 1);
                return 2048;
            }
        }
        public int this[int index] => start + index;

        public IEnumerator<int> GetEnumerator() => Enumerable.Range(start, Count).GetEnumerator();

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    [TestMethod]
    public void ProjectChunkedValuesParallel_PreservesOffsetsAndLengthsOfRetainedViews()
    {
        var source = Enumerable.Range(0, 10000).ToArray();
        IReadOnlyList<int>[] chunks = [new RowChunk<int>(source, 23, 4096), new RowChunk<int>(source, 4500, 2800)];
        var actual = TypedProjectionRows
            .ProjectChunkedValuesParallel(
                chunks,
                2,
                static value => value % 2 == 0,
                static value => value,
                TestContext.CancellationToken
            )
            .ToArray();
        CollectionAssert.AreEqual(
            source[23..4119].Concat(source[4500..7300]).Where(value => value % 2 == 0).ToArray(),
            actual
        );
    }

    [TestMethod]
    public async Task ProjectChunkedValuesParallel_CancellationStopsWaitingForBlockedWorker()
    {
        using var watchdog = new TestWatchdog(TestContext.CancellationToken);
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.CancellationToken);
        var started = TestWatchdog.Signal();
        var finished = TestWatchdog.Signal();
        using var release = new ManualResetEventSlim();
        IReadOnlyList<int>[] chunks = Enumerable.Range(0, 8192).Chunk(2048).ToArray();
        using var rows = TypedProjectionRows
            .ProjectChunkedValuesParallel(
                chunks,
                2,
                static _ => true,
                value =>
                {
                    if (value == 128)
                    {
                        started.TrySetResult();
                        try
                        {
                            watchdog.Wait(release, "worker release");
                        }
                        finally
                        {
                            finished.TrySetResult();
                        }
                    }
                    return value;
                },
                cancellation.Token
            )
            .GetEnumerator();

        for (var index = 0; index < 128; index++)
        {
            Assert.IsTrue(rows.MoveNext());
            Assert.AreEqual(index, rows.Current);
        }
        var next = TestWatchdog.StartWorker(() => Assert.Throws<OperationCanceledException>(() => rows.MoveNext()));
        try
        {
            await watchdog.ReachedBeforeCompletionAsync(started.Task, next, "blocked projection");
            cancellation.Cancel();
            await watchdog.WaitAsync(next, "cancellation before worker release");
        }
        finally
        {
            release.Set();
            await watchdog.WaitAsync(finished.Task, "worker cleanup");
        }
    }

    [TestMethod]
    public void ProjectChunkedValuesParallel_FirstDoesNotReadAheadOrProjectLaterValues()
    {
        var calls = 0;
        var rows = TypedProjectionRows.ProjectChunkedValuesParallel(
            ThrowingChunks(new InvalidOperationException("Unexpected source read.")),
            2,
            static _ => true,
            value =>
            {
                calls++;
                return value;
            },
            TestContext.CancellationToken
        );
        Assert.AreEqual(0, rows.First());
        Assert.AreEqual(1, calls);

        IReadOnlyList<int>[] chunks = Enumerable.Range(0, 8192).Chunk(2048).ToArray();
        calls = 0;
        var first = TypedProjectionRows
            .ProjectChunkedValuesParallel(
                chunks,
                2,
                static value => value >= 3,
                value =>
                {
                    Interlocked.Increment(ref calls);
                    return value;
                },
                TestContext.CancellationToken
            )
            .First();
        Assert.AreEqual(3, first);
        Assert.AreEqual(1, calls);
    }

    [TestMethod]
    public void ProjectChunkedValuesParallel_PreservesThePrefixBeforeALaterRangeFails()
    {
        IReadOnlyList<int>[] chunks = [Enumerable.Range(0, 32_768).ToArray()];
        var error = new InvalidOperationException("second range");
        using var rows = TypedProjectionRows
            .ProjectChunkedValuesParallel(
                chunks,
                2,
                static value => value >= 5,
                value => value == 650 ? throw error : value,
                TestContext.CancellationToken
            )
            .GetEnumerator();
        for (var expected = 5; expected < 650; expected++)
        {
            Assert.IsTrue(rows.MoveNext());
            Assert.AreEqual(expected, rows.Current);
        }
        Assert.AreSame(error, Assert.Throws<InvalidOperationException>(() => rows.MoveNext()));
    }

    [TestMethod]
    public void ProjectChunkedValuesParallel_UnknownSourceMayReuseTheFirstBuffer()
    {
        var actual = TypedProjectionRows
            .ProjectChunkedValuesParallel(
                Read(),
                2,
                static _ => true,
                static value => value,
                TestContext.CancellationToken
            )
            .ToArray();
        CollectionAssert.AreEqual(Enumerable.Range(0, 8192).ToArray(), actual);

        static IEnumerable<IReadOnlyList<int>> Read()
        {
            var buffer = new int[2048];
            for (var start = 0; start < 8192; start += buffer.Length)
            {
                for (var i = 0; i < buffer.Length; i++)
                    buffer[i] = start + i;
                yield return buffer;
            }
        }
    }

    [TestMethod]
    public void ProjectChunkedValuesParallel_BoundedWhenConsumerPausesAndCancels()
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.CancellationToken);
        var chunks = Enumerable.Range(0, 64).Select(index => new ObservedChunk(index * 2048)).ToArray();
        using var rows = TypedProjectionRows
            .ProjectChunkedValuesParallel<int, int>(
                chunks,
                2,
                static _ => true,
                static value => value,
                cancellation.Token
            )
            .GetEnumerator();
        for (var index = 0; index <= 128; index++)
        {
            Assert.IsTrue(rows.MoveNext());
            Assert.AreEqual(index, rows.Current);
        }
        Assert.IsTrue(chunks[0].Accessed);
        Assert.IsFalse(chunks.Skip(1).Any(chunk => chunk.Accessed));
        cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(() => rows.MoveNext());
    }

    [TestMethod]
    public void TypedProjectionRows_ProjectValuesSerial_WhenCancelled_ShouldThrow()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            TypedProjectionRows
                .ProjectValuesSerial(
                    Enumerable.Range(0, 10),
                    static _ => true,
                    static value => value,
                    cancellation.Token
                )
                .ToArray()
        );
    }

    [TestMethod]
    public void TableProjectionRows_ProjectRowsSerial_WhenCancelled_ShouldThrow()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            TableProjectionRows
                .ProjectRowsSerial(
                    Enumerable.Range(0, 10),
                    static _ => true,
                    static value => new TestRow([value]),
                    cancellation.Token
                )
                .ToArray()
        );
    }

    [TestMethod]
    public void ProjectRowsParallel_ShouldPreserveDeterministicShardOrder()
    {
        var rows = Enumerable.Range(0, 10_000).ToArray();

        var shards = EvaluationHelper.ProjectRowsParallel<int, TestRow>(
            rows,
            maxDegreeOfParallelism: 4,
            static value => value % 3 == 0,
            static value => new TestRow([value * 2]),
            CancellationToken.None
        );

        var projected = shards.SelectMany(static shard => shard).Select(static row => (int)row.ReadValue(0)).ToArray();
        var expected = rows.Where(static value => value % 3 == 0).Select(static value => value * 2).ToArray();

        CollectionAssert.AreEqual(expected, projected);
    }

    [TestMethod]
    public void GetParallelProjectionRowsOrEmpty_WithReusableChunksAboveThreshold_ShouldReturnRows()
    {
        IReadOnlyList<IReadOnlyList<int>> chunks =
        [
            Enumerable.Range(0, 2_048).ToArray(),
            Enumerable.Range(2_048, 2_048).ToArray(),
        ];

        var rows = EvaluationHelper.GetParallelProjectionRowsOrEmpty(chunks, threshold: 4_096);

        Assert.AreEqual(4_096, rows.Count);
        Assert.AreEqual(0, rows[0]);
        Assert.AreEqual(4_095, rows[^1]);
    }

    [TestMethod]
    public void GetParallelProjectionRowsOrEmpty_WithDuplicateChunkStarts_ShouldIndexNonemptyChunks()
    {
        IReadOnlyList<int>[] chunks =
        [
            [],
            [],
            [42],
        ];

        var rows = EvaluationHelper.GetParallelProjectionRowsOrEmpty(chunks, threshold: 4_096);

        Assert.AreEqual(42, rows[0]);
    }

    [TestMethod]
    public void ProjectChunkedValuesParallel_WithEmptyAndUnevenChunks_ShouldPreserveOrderAcrossWorkerBoundaries()
    {
        IReadOnlyList<int>[] chunks =
        [
            [],
            Enumerable.Range(0, 1_001).ToArray(),
            [],
            [],
            Enumerable.Range(1_001, 3_495).ToArray(),
            [],
            Enumerable.Range(4_496, 505).ToArray(),
            [],
        ];
        var visits = new int[5_001];

        var projected = TypedProjectionRows.ProjectChunkedValuesParallel(
            chunks,
            maxDegreeOfParallelism: 4,
            value => Interlocked.Increment(ref visits[value]) == 1 && value % 3 == 0,
            static value => value * 2,
            CancellationToken.None
        );

        CollectionAssert.AreEqual(
            Enumerable
                .Range(0, visits.Length)
                .Where(static value => value % 3 == 0)
                .Select(static value => value * 2)
                .ToArray(),
            projected.ToArray()
        );
        CollectionAssert.AreEqual(Enumerable.Repeat(1, visits.Length).ToArray(), visits);
    }

    [TestMethod]
    public void GetParallelAggregationRowsOrEmpty_WithAllEmptyChunks_ShouldExposeNoRows()
    {
        IReadOnlyList<int>[] chunks =
        [
            [],
            [],
            [],
        ];

        var rows = EvaluationHelper.GetParallelAggregationRowsOrEmpty(chunks, threshold: 4_096);

        Assert.IsEmpty(rows);
    }

    [TestMethod]
    public void GetParallelProjectionRowsOrEmpty_WithIteratorChunksAboveThreshold_ShouldMaterializeRows()
    {
        var chunks = CreateChunks();

        var rows = EvaluationHelper.GetParallelProjectionRowsOrEmpty(chunks, threshold: 4_096);

        Assert.AreEqual(4_096, rows.Count);
        Assert.AreEqual(0, rows[0]);
        Assert.AreEqual(4_095, rows[^1]);

        static IEnumerable<IReadOnlyList<int>> CreateChunks()
        {
            yield return Enumerable.Range(0, 4_096).ToArray();
        }
    }

    [TestMethod]
    public void ProjectRowsParallel_WhenPredicateRejectsAllRows_ShouldPublishEmptyShard()
    {
        var shards = EvaluationHelper.ProjectRowsParallel<int, TestRow>(
            [1, 2, 3],
            maxDegreeOfParallelism: 4,
            static _ => false,
            static value => new TestRow([value]),
            CancellationToken.None
        );

        Assert.HasCount(1, shards);
        Assert.AreEqual(0, shards[0].Count);
    }

    [TestMethod]
    public void ProjectRowsParallel_WithoutPredicate_ShouldFilterNullProjectedRows()
    {
        var shards = EvaluationHelper.ProjectRowsParallel<int, TestRow>(
            [1, 2, 3],
            maxDegreeOfParallelism: 4,
            static value => value == 2 ? null! : new TestRow([value]),
            CancellationToken.None
        );

        var projected = shards.SelectMany(static shard => shard).Select(static row => (int)row.ReadValue(0)).ToArray();

        CollectionAssert.AreEqual(new[] { 1, 3 }, projected);
    }

    [TestMethod]
    public void ProjectChunkedValuesParallel_WhenRowsAreEmpty_ShouldReturnNoRows()
    {
        var projected = TypedProjectionRows.ProjectChunkedValuesParallel<int, int>(
            [Array.Empty<int>()],
            maxDegreeOfParallelism: 4,
            static _ => true,
            static value => value,
            CancellationToken.None
        );

        Assert.AreEqual(0, projected.Count());
    }

    [TestMethod]
    [DoNotParallelize]
    [DataRow(1)]
    [DataRow(128)]
    public void ProjectChunkedValuesParallel_ShouldProcessChunksConcurrentlyAfterExamining128Inputs(int stride)
    {
        using var watchdog = new TestWatchdog(TestContext.CancellationToken);
        using var bothWorkersStarted = new CountdownEvent(2);
        var startedWorkers = 0;

        var projected = TypedProjectionRows
            .ProjectChunkedValuesParallel(
                CreateRangeChunks(2_048, 0, 2_048).ToArray(),
                maxDegreeOfParallelism: 2,
                value => value % stride == 0,
                value =>
                {
                    if (value is 128 or 640)
                    {
                        Interlocked.Increment(ref startedWorkers);
                        bothWorkersStarted.Signal();
                        bothWorkersStarted.Wait(watchdog.Token);
                    }

                    return value;
                },
                watchdog.Token
            )
            .Take(128 / stride + 1)
            .ToArray();

        CollectionAssert.AreEqual(Enumerable.Range(0, 129).Where(value => value % stride == 0).ToArray(), projected);
        Assert.AreEqual(2, startedWorkers);
    }

    [TestMethod]
    public void ProjectChunkedValuesParallel_WhenBelowThreshold_ShouldProjectOnCallerThread()
    {
        var callerThread = Environment.CurrentManagedThreadId;
        var projectionThreads = new ConcurrentQueue<int>();

        var projected = TypedProjectionRows
            .ProjectChunkedValuesParallel(
                CreateSingleValueChunks(0, 1, 2),
                maxDegreeOfParallelism: 4,
                static _ => true,
                value =>
                {
                    projectionThreads.Enqueue(Environment.CurrentManagedThreadId);
                    return value;
                },
                CancellationToken.None
            )
            .ToArray();

        CollectionAssert.AreEqual(new[] { 0, 1, 2 }, projected);
        Assert.IsTrue(projectionThreads.All(thread => thread == callerThread));
    }

    [TestMethod]
    public void ProjectChunkedValuesParallel_WhenUnknownSourceReusesLaterBuffer_ShouldConsumeEachChunkBeforeAdvancing()
    {
        var caller = Environment.CurrentManagedThreadId;
        var ownerThreads = new ConcurrentQueue<int>();

        var projected = TypedProjectionRows
            .ProjectChunkedValuesParallel(
                ReadChunks(),
                4,
                static _ => true,
                value =>
                {
                    ownerThreads.Enqueue(Environment.CurrentManagedThreadId);
                    return value;
                },
                CancellationToken.None
            )
            .ToArray();

        CollectionAssert.AreEqual(Enumerable.Range(0, 8_192).ToArray(), projected);
        Assert.IsTrue(ownerThreads.All(thread => thread == caller));

        static IEnumerable<IReadOnlyList<int>> ReadChunks()
        {
            foreach (var chunk in Enumerable.Range(0, 2_048).Chunk(32))
                yield return chunk;

            var buffer = new int[32];
            for (var start = 2_048; start < 8_192; start += buffer.Length)
            {
                for (var offset = 0; offset < buffer.Length; offset++)
                    buffer[offset] = start + offset;
                yield return buffer;
            }
        }
    }

    [TestMethod]
    public void ProjectChunkedValuesParallel_WhenLateProjectionFails_ShouldReturnEarlierRowsBeforeFailure()
    {
        IReadOnlyList<int>[] chunks = Enumerable.Range(0, 8_192).Chunk(32).ToArray();
        var results = new List<int>();

        var failure = Assert.Throws<InvalidOperationException>(() =>
            results.AddRange(
                TypedProjectionRows.ProjectChunkedValuesParallel(
                    chunks,
                    2,
                    static _ => true,
                    static value => value == 4_105 ? throw new InvalidOperationException("row 4105") : value,
                    CancellationToken.None
                )
            )
        );

        Assert.AreEqual("row 4105", failure.Message);
        CollectionAssert.AreEqual(Enumerable.Range(0, 4_105).ToArray(), results);
    }

    [TestMethod]
    public void ProjectChunkedValuesParallel_WhenReadAheadFails_ShouldSurfaceEarlierProjectionFailureFirst()
    {
        var chunks = DataSourceLifecycle.Read(new FaultingTailSource(), "#test", "rows", "r", "r:1");
        var results = new List<int>();

        var failure = Assert.Throws<InvalidOperationException>(() =>
            results.AddRange(
                TypedProjectionRows.ProjectChunkedValuesParallel(
                    chunks,
                    2,
                    static _ => true,
                    static value => value == 4_097 ? throw new InvalidOperationException("earlier projection") : value,
                    CancellationToken.None
                )
            )
        );

        Assert.AreEqual("earlier projection", failure.Message);
        CollectionAssert.AreEqual(Enumerable.Range(0, 4_097).ToArray(), results);
    }

    private sealed class FaultingTailSource : RowSourceBase<int>
    {
        protected override void CollectChunks(IChunkWriter<int> writer)
        {
            foreach (var chunk in Enumerable.Range(0, 4_096).Chunk(32))
                writer.Write(chunk);

            writer.Write([4_096, 4_097]);
            throw new FormatException("later datasource enumeration failure");
        }
    }

    [TestMethod]
    [DoNotParallelize]
    public void ProjectChunkedValuesParallel_WhenChunksCompleteOutOfOrder_ShouldPreserveSourceOrder()
    {
        using var watchdog = new TestWatchdog(TestContext.CancellationToken);
        using var secondChunkStarted = new ManualResetEventSlim();

        var projected = TypedProjectionRows
            .ProjectChunkedValuesParallel(
                CreateRangeChunks(2_048, 0, 2_048).ToArray(),
                maxDegreeOfParallelism: 2,
                // Leave one full worker range in the first chunk after initial demand.
                static value =>
                    value >= 1_535,
                value =>
                {
                    if (value == 1_536)
                        secondChunkStarted.Wait(watchdog.Token);

                    if (value == 2_048)
                        secondChunkStarted.Set();

                    return value;
                },
                watchdog.Token
            )
            .ToArray();

        CollectionAssert.AreEqual(Enumerable.Range(1_535, 4_096 - 1_535).ToArray(), projected);
    }

    [TestMethod]
    public void ProjectChunkedValuesParallel_WhenConsumerStopsEarly_ShouldDisposeSourceEnumerator()
    {
        var chunks = new TrackingChunkEnumerable();
        using var enumerator = TypedProjectionRows
            .ProjectChunkedValuesParallel(
                chunks,
                maxDegreeOfParallelism: 2,
                static _ => true,
                static value => value,
                CancellationToken.None
            )
            .GetEnumerator();

        Assert.IsTrue(enumerator.MoveNext());
        Assert.AreEqual(0, enumerator.Current);

        enumerator.Dispose();

        Assert.IsTrue(chunks.Disposed);
    }

    [TestMethod]
    public void ProjectChunkedValuesParallel_WhenProjectionThrows_ShouldPropagateException()
    {
        var expected = new InvalidOperationException("projection failed");

        var actual = Assert.Throws<InvalidOperationException>(() =>
            TypedProjectionRows
                .ProjectChunkedValuesParallel(
                    CreateSingleValueChunks(0, 1),
                    maxDegreeOfParallelism: 2,
                    static _ => true,
                    value => value == 1 ? throw expected : value,
                    CancellationToken.None
                )
                .ToArray()
        );

        Assert.AreSame(expected, actual);
    }

    [TestMethod]
    public void ProjectChunkedValuesParallel_WhenSourceThrows_ShouldPropagateException()
    {
        var expected = new InvalidOperationException("source failed");

        var actual = Assert.Throws<InvalidOperationException>(() =>
            TypedProjectionRows
                .ProjectChunkedValuesParallel(
                    ThrowingChunks(expected),
                    maxDegreeOfParallelism: 2,
                    static _ => true,
                    static value => value,
                    CancellationToken.None
                )
                .ToArray()
        );

        Assert.AreSame(expected, actual);
    }

    [TestMethod]
    public void ProjectChunkedValuesParallel_WhenRowsAreRejectedOrChunksAreEmpty_ShouldReturnAcceptedRows()
    {
        var projected = TypedProjectionRows
            .ProjectChunkedValuesParallel(
                new IReadOnlyList<int>[] { Array.Empty<int>(), new[] { 0, 1, 2 }, Array.Empty<int>(), new[] { 3, 4 } },
                maxDegreeOfParallelism: 2,
                static value => value % 2 == 0,
                static value => value * 10,
                CancellationToken.None
            )
            .ToArray();

        CollectionAssert.AreEqual(new[] { 0, 20, 40 }, projected);
    }

    [TestMethod]
    public void ProjectChunkedRowsParallel_ShouldProjectTableRowsInSourceOrder()
    {
        var projected = EvaluationHelper
            .ProjectChunkedRowsParallel<int, TestRow>(
                CreateSingleValueChunks(0, 1, 2, 3),
                maxDegreeOfParallelism: 2,
                static value => value % 2 == 1,
                static value => new TestRow([value * 10]),
                CancellationToken.None
            )
            .Select(static row => (int)row.ReadValue(0))
            .ToArray();

        CollectionAssert.AreEqual(new[] { 10, 30 }, projected);
    }

    private static IEnumerable<IReadOnlyList<int>> CreateSingleValueChunks(params int[] values)
    {
        foreach (var value in values)
            yield return [value];
    }

    private static IEnumerable<IReadOnlyList<int>> CreateRangeChunks(int chunkSize, params int[] starts)
    {
        foreach (var start in starts)
            yield return Enumerable.Range(start, chunkSize).ToArray();
    }

    private static IEnumerable<IReadOnlyList<int>> ThrowingChunks(Exception exception)
    {
        yield return [0];
        throw exception;
    }

    private sealed class TrackingChunkEnumerable : IEnumerable<IReadOnlyList<int>>
    {
        public bool Disposed { get; private set; }

        public IEnumerator<IReadOnlyList<int>> GetEnumerator()
        {
            try
            {
                var value = 0;
                while (true)
                    yield return [value++];
            }
            finally
            {
                Disposed = true;
            }
        }

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}
