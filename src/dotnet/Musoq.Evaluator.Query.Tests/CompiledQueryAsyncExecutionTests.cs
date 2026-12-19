using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Tests.Components;
using Musoq.Runtime;
using Musoq.Runtime.Tables;
using Musoq.Schema;
using Musoq.Tests.Common;

namespace Musoq.Evaluator.Tests;

[TestClass]
public sealed class CompiledQueryAsyncExecutionTests
{
    [TestMethod]
    public async Task RunAsync_ShouldUseTrueAsyncRunnableWithoutCallingSynchronousRun()
    {
        using var watchdog = new TestWatchdog();
        using var runnable = new AsyncParameterizedRunnable();
        using var query = new CompiledQuery(runnable);
        global::Musoq.Tests.Common.NativeParameterFixture.Set(
            query.TypedParameters,
            query.ParameterDefinitions,
            "value",
            1
        );

        var execution = query.RunAsync().ToTestTableAsync();
        await TestWatchdog.WithCleanupAsync(
            async () =>
            {
                await watchdog.ReachedBeforeCompletionAsync(runnable.Started.Task, execution, "the async runnable");
                query.TypedParameters.Set("value", 2);
            },
            () =>
            {
                runnable.Release.TrySetResult(true);
                return execution;
            }
        );
        using var result = await execution;

        Assert.AreEqual(1, runnable.AsyncRunCount);
        Assert.AreEqual(0, runnable.SynchronousRunCount);
        Assert.AreEqual(1, result[0].ReadValue(0));

        query.TypedParameters.Set("value", 2);
        using var next = await query.RunAsync().ToTestTableAsync();
        Assert.AreEqual(2, next[0].ReadValue(0));
    }

    [TestMethod]
    public async Task RunAsync_ShouldUseInlineSynchronousFallbackWhenNoAsyncContractExists()
    {
        var runnable = new InlineRunnable();
        using var query = new CompiledQuery(runnable);

        var result = await query.RunAsync().ToTestTableAsync();

        Assert.IsNotNull(result);
        Assert.AreEqual(1, runnable.RunCount);
    }

    [TestMethod]
    public async Task RunAsync_ShouldPreserveCancellationDuringTrueAsyncExecution()
    {
        using var watchdog = new TestWatchdog();
        using var runnable = new AsyncParameterizedRunnable();
        using var query = new CompiledQuery(runnable);
        using var cancellation = new CancellationTokenSource();

        var execution = query.RunAsync(cancellation.Token).ToTestTableAsync();
        var cancellationAssertion = AssertThrowsAsync<OperationCanceledException>(() => execution);
        await TestWatchdog.WithCleanupAsync(
            async () =>
            {
                await watchdog.ReachedBeforeCompletionAsync(runnable.Started.Task, execution, "the async runnable");
                cancellation.Cancel();
                await watchdog.WaitAsync(cancellationAssertion, "query cancellation");
            },
            () =>
            {
                cancellation.Cancel();
                runnable.Release.TrySetResult(true);
                return cancellationAssertion;
            }
        );
    }

    [TestMethod]
    public async Task Dispose_ShouldKeepActiveAsyncReaderAliveAndRejectLaterRuns()
    {
        using var watchdog = new TestWatchdog();
        using var runnable = new AsyncParameterizedRunnable();
        using var query = new CompiledQuery(runnable);
        global::Musoq.Tests.Common.NativeParameterFixture.Set(
            query.TypedParameters,
            query.ParameterDefinitions,
            "value",
            3
        );

        var execution = query.RunAsync().ToTestTableAsync();
        Task? disposal = null;
        await TestWatchdog.WithCleanupAsync(
            async () =>
            {
                await watchdog.ReachedBeforeCompletionAsync(runnable.Started.Task, execution, "the async runnable");
                disposal = TestWatchdog.StartWorker(query.Dispose);
                await watchdog.WaitAsync(disposal, "closing admission");
                Assert.IsFalse(runnable.DisposedBeforeExecutionCompleted);
                Assert.ThrowsExactly<ObjectDisposedException>(() => query.RunAsync());
                runnable.Release.TrySetResult(true);
                await watchdog.WaitAsync(Task.WhenAll(execution, disposal), "execution and disposal");
            },
            () =>
            {
                runnable.Release.TrySetResult(true);
                return Task.WhenAll(execution, disposal ?? Task.CompletedTask);
            }
        );
        using var result = await execution;

        Assert.IsFalse(runnable.DisposedBeforeExecutionCompleted);
        await AssertThrowsAsync<ObjectDisposedException>(() => query.RunAsync().ToTestTableAsync());
    }

    private abstract class RunnableBase : IRowRunnable
    {
        public ISchemaProvider Provider { get; set; } = new ThrowingSchemaProvider();

        public IReadOnlyDictionary<
            string,
            IReadOnlyDictionary<string, string>
        > SourceRuntimeSettingsBySourceContextId { get; set; } =
            new Dictionary<string, IReadOnlyDictionary<string, string>>();

        public IReadOnlyDictionary<
            string,
            IReadOnlyList<SourceRuntimeSettingDescription>
        > SourceRuntimeSettingDescriptionsBySourceContextId { get; set; } =
            new Dictionary<string, IReadOnlyList<SourceRuntimeSettingDescription>>();

        public IReadOnlyDictionary<string, SourceExecutionPlan> SourceExecutionPlans { get; set; } =
            new Dictionary<string, SourceExecutionPlan>();

        public ILogger Logger { get; set; } = NullLogger.Instance;

        public event QueryPhaseEventHandler? PhaseChanged
        {
            add { }
            remove { }
        }

        public event DataSourceEventHandler? DataSourceProgress
        {
            add { }
            remove { }
        }

        public ResultColumns ResultColumns { get; } = new(new Column("Value", typeof(int), 0));
        public abstract IEnumerable<IReadOnlyRow> Stream(QueryRunContext context);
    }

    private sealed class AsyncParameterizedRunnable
        : RunnableBase,
            IAsyncStreamRunnable<IReadOnlyRow>,
            IParameterizedRunnable,
            ITypedParameterizedRunnable,
            IDisposable
    {
        internal readonly TaskCompletionSource Started = TestWatchdog.Signal();
        internal readonly TaskCompletionSource<bool> Release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _executionCompleted;
        private int _disposedBeforeExecutionCompleted;

        public TypedParameterSnapshot TypedParameters { get; set; } = TypedParameterSnapshot.Empty;

        public IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions { get; } = [];

        public IReadOnlyList<ScriptParameterContract> ParameterContracts { get; } = [];

        public int AsyncRunCount { get; private set; }

        public int SynchronousRunCount { get; private set; }

        public bool DisposedBeforeExecutionCompleted => Volatile.Read(ref _disposedBeforeExecutionCompleted) != 0;

        public override IEnumerable<IReadOnlyRow> Stream(QueryRunContext context)
        {
            SynchronousRunCount++;
            return [new ValueRow(context.TypedParameters.GetRequired<int>("value"))];
        }

        public async IAsyncEnumerable<IReadOnlyRow> StreamAsync(QueryRunContext context)
        {
            AsyncRunCount++;
            Started.TrySetResult();
            try
            {
                await Release.Task.WaitAsync(context.CancellationToken);
                yield return new ValueRow(context.TypedParameters.GetRequired<int>("value"));
            }
            finally
            {
                Volatile.Write(ref _executionCompleted, 1);
            }
        }

        public void Dispose()
        {
            if (Volatile.Read(ref _executionCompleted) == 0)
                Volatile.Write(ref _disposedBeforeExecutionCompleted, 1);
        }
    }

    private sealed class InlineRunnable : RunnableBase
    {
        public int RunCount { get; private set; }

        public override IEnumerable<IReadOnlyRow> Stream(QueryRunContext context)
        {
            RunCount++;
            return [];
        }
    }

    private sealed class ValueRow(int value) : Row
    {
        public override void VisitColumns<TVisitor>(ref TVisitor visitor) =>
            TypedColumnVisit.Apply(0, value, ref visitor);

        public override int Count => 1;
    }

    private sealed class ThrowingSchemaProvider : ISchemaProvider
    {
        public ISchema GetSchema(string schema) =>
            throw new NotSupportedException("This runnable does not expose a schema.");
    }

    private static async Task AssertThrowsAsync<TException>(Func<Task> action)
        where TException : Exception
    {
        try
        {
            await action();
        }
        catch (TException)
        {
            return;
        }

        Assert.Fail($"Expected {typeof(TException).Name}.");
    }
}
