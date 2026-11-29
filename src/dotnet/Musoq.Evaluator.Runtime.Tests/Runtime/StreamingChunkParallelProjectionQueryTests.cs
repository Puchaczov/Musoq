using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Converter;
using Musoq.Evaluator.Tests.Components;
using Musoq.Evaluator.Tests.Schema.Generic;
using Musoq.Plugins;
using Musoq.Plugins.Attributes;
using Musoq.Schema;
using Musoq.Schema.DataSources;
using Musoq.Tests.Common;

namespace Musoq.Evaluator.Tests.Runtime;

[global::Musoq.Tests.Common.CultureTestClass]
public sealed class StreamingChunkParallelProjectionQueryTests
{
    private readonly ILoggerResolver _loggerResolver = new TestsLoggerResolver();

    [TestMethod]
    [DoNotParallelize]
    [DataRow(2_048, false)]
    [DataRow(32, false)]
    [DataRow(32, true)]
    public void StreamingRowSource_WhenParallelized_ShouldProjectChunksConcurrentlyAndKeepOrder(
        int chunkSize,
        bool reportProgress
    )
    {
        const string query = "select Synchronize(Value) from #schema.rows()";
        var compilationOptions = new CompilationOptions(
            ParallelizationMode.Full,
            usePrimitiveTypeValidation: false,
            maxDegreeOfParallelismOverride: 2,
            forceTableResultMaterialization: true
        );
        using var watchdog = new TestWatchdog();
        var firstWorkerValue = chunkSize == 32 ? 4_096 : 0;
        using var probe = new ProjectionConcurrencyProbe(watchdog, firstWorkerValue, firstWorkerValue + chunkSize);
        var rows = Enumerable.Range(0, 8_192).Select(value => new StreamingProjectionEntity(value)).ToArray();
        var rowSource = new StreamingProjectionRowSource(rows, chunkSize);
        var schema = new GenericSchema<StreamingProjectionLibrary>(
            new Dictionary<string, (ISchemaTable SchemaTable, object RowSource)>
            {
                { "rows", (new GenericEntityTable<StreamingProjectionEntity>(), rowSource) },
            },
            executionPermissions: SourceExecutionPermissions.ConcurrentRowProcessing
        );
        var schemaProvider = new GenericSchemaProvider(new Dictionary<string, ISchema> { { "#schema", schema } });

        var inspection = InstanceCreator.CompileForInspection(
            query,
            Guid.NewGuid().ToString(),
            schemaProvider,
            _loggerResolver,
            compilationOptions
        );

        Assert.Contains("EvaluationHelper.ProjectChunkedRowsParallel<", inspection.GeneratedCSharpCode);

        StreamingProjectionLibrary.Probe = probe;

        try
        {
            using var vm = InstanceCreator.CompileForExecution(
                query,
                Guid.NewGuid().ToString(),
                schemaProvider,
                _loggerResolver,
                compilationOptions
            );

            if (reportProgress)
                vm.QueryProgress += static (_, _) => { };

            using var table = vm.Run(watchdog.Token);

            Assert.AreEqual(rows.Length, table.Count);
            CollectionAssert.AreEqual(
                rows.Select(row => row.Value).Cast<object>().ToArray(),
                table.Select(row => row.ReadValue(0)).ToArray()
            );
            Assert.IsTrue(
                probe.MaxConcurrentCalls >= 2,
                $"Expected chunk projection to overlap work, but max concurrency was {probe.MaxConcurrentCalls}."
            );
        }
        finally
        {
            StreamingProjectionLibrary.Probe = null;
        }
    }

    public sealed record StreamingProjectionEntity(int Value);

    private sealed class StreamingProjectionRowSource(IReadOnlyList<StreamingProjectionEntity> rows, int chunkSize)
        : RowSourceBase<StreamingProjectionEntity>
    {
        protected override void CollectChunks(IChunkWriter<StreamingProjectionEntity> writer)
        {
            for (var index = 0; index < rows.Count; index += chunkSize)
            {
                var count = Math.Min(chunkSize, rows.Count - index);
                var chunk = new StreamingProjectionEntity[count];
                for (var chunkIndex = 0; chunkIndex < count; chunkIndex++)
                    chunk[chunkIndex] = rows[index + chunkIndex];

                writer.Write(chunk);
            }
        }
    }

    public sealed class StreamingProjectionLibrary : LibraryBase
    {
        public static ProjectionConcurrencyProbe? Probe { get; set; }

        [BindableMethod(ExecutionPermissions = FunctionExecutionPermissions.ConcurrentInvocations)]
        public int Synchronize(int value)
        {
            return Probe?.Synchronize(value) ?? value;
        }
    }

    public sealed class ProjectionConcurrencyProbe(TestWatchdog watchdog, int first, int second) : IDisposable
    {
        private readonly ManualResetEventSlim _twoCallsStarted = new(false);
        private int _currentCalls;
        private int _maxConcurrentCalls;

        public int MaxConcurrentCalls => Volatile.Read(ref _maxConcurrentCalls);

        public int Synchronize(int value)
        {
            if (value != first && value != second)
                return value;

            var current = Interlocked.Increment(ref _currentCalls);
            UpdateMax(current);

            try
            {
                if (current >= 2)
                    _twoCallsStarted.Set();
                else
                    watchdog.Wait(_twoCallsStarted, "two projection workers to overlap");

                return value;
            }
            finally
            {
                Interlocked.Decrement(ref _currentCalls);
            }
        }

        public void Dispose() => _twoCallsStarted.Dispose();

        private void UpdateMax(int current)
        {
            while (true)
            {
                var observed = Volatile.Read(ref _maxConcurrentCalls);
                if (observed >= current)
                    return;

                if (Interlocked.CompareExchange(ref _maxConcurrentCalls, current, observed) == observed)
                    return;
            }
        }
    }
}
