using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Musoq.Evaluator.Exceptions;
using Musoq.Evaluator.Tests.Components;
using Musoq.Parser.Diagnostics;
using Musoq.Runtime;
using Musoq.Runtime.Exceptions;
using Musoq.Runtime.Tables;
using Musoq.Schema;
using Musoq.Tests.Common;

namespace Musoq.Evaluator.Tests.Runtime;

[TestClass]
public sealed partial class CompiledQueryReaderTests
{
    private static readonly Column[] Columns = [new("Value", typeof(string), 0)];

    [TestMethod]
    public void Run_WhenUnexpectedRunnableFailureOccurs_ShouldExposeSafeExecutionDiagnostic()
    {
        var query = new CompiledQuery(
            new RowRunnable((_, _) => throw new InvalidOperationException("private execution detail"))
        );

        var exception = Assert.Throws<QueryExecutionException>(() => query.Run().First());

        Assert.AreEqual(DiagnosticCode.MQ9002_InternalExecutionError, exception.Envelope!.Code);
        Assert.IsFalse(exception.FormatText().Contains("private execution detail", StringComparison.Ordinal));
        Assert.IsTrue(exception.FormatVerboseText().Contains("private execution detail", StringComparison.Ordinal));
    }

    [TestMethod]
    public void Run_WhenDeferredRowsRaiseUnexpectedFailure_ShouldExposeSafeExecutionDiagnostic()
    {
        var query = new CompiledQuery(new RowRunnable((_, token) => Rows(token)));

        var table = query.Run();
        var exception = Assert.Throws<QueryExecutionException>(() => _ = table.Count());

        Assert.AreEqual(DiagnosticCode.MQ9002_InternalExecutionError, exception.Envelope!.Code);
        Assert.IsFalse(exception.FormatText().Contains("private deferred detail", StringComparison.Ordinal));
        return;

        static IEnumerable<TestRow> Rows(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            throw new InvalidOperationException("private deferred detail");
        }
    }

    [TestMethod]
    public void Run_ShouldReadOneRowPerMove()
    {
        var factoryCalls = 0;
        var enumeratedRows = 0;
        var query = new CompiledQuery(new RowRunnable((_, token) => Rows(token)));

        var table = query.Run(CancellationToken.None);

        Assert.AreEqual(0, factoryCalls);
        Assert.AreEqual(0, enumeratedRows);

        using var reader = table.GetEnumerator();
        Assert.IsTrue(reader.MoveNext());
        Assert.AreEqual(1, factoryCalls);
        Assert.AreEqual(1, enumeratedRows);
        Assert.AreEqual("a", reader.Current.GetValue<string>(0));
        Assert.IsTrue(reader.MoveNext());
        Assert.AreEqual(2, enumeratedRows);
        Assert.IsFalse(reader.MoveNext());
        Assert.ThrowsExactly<InvalidOperationException>(() => table.GetEnumerator());
        return;

        IEnumerable<TestRow> Rows(CancellationToken token)
        {
            factoryCalls++;
            token.ThrowIfCancellationRequested();
            enumeratedRows++;
            yield return new TestRow("a");
            enumeratedRows++;
            yield return new TestRow("b");
        }
    }

    [TestMethod]
    public void Run_WhenTokenIsCancelledAfterRun_ShouldThrowOnFirstAccess()
    {
        using var cancellation = new CancellationTokenSource();
        var query = new CompiledQuery(new RowRunnable((_, token) => Rows(token)));

        var table = query.Run(cancellation.Token);
        cancellation.Cancel();

        Assert.Throws<OperationCanceledException>(() => _ = table.Count());
        return;

        static IEnumerable<TestRow> Rows(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            yield return new TestRow("a");
        }
    }

    [TestMethod]
    public void Run_WhenDeferredScriptParameterBindingFails_ShouldWrapOnFirstAccess()
    {
        var query = new CompiledQuery(new RowRunnable((_, token) => Rows(token)));

        var table = query.Run(CancellationToken.None);
        var exception = Assert.Throws<QueryExecutionException>(() => _ = table.Count());

        Assert.IsInstanceOfType<ScriptParameterBindingException>(exception.InnerException);
        return;

        static IEnumerable<TestRow> Rows(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            throw ScriptParameterBindingException.MissingRequired("p");
        }
    }

    [TestMethod]
    public void Run_WhenDeferredRowsRaiseEvents_ShouldForwardThemAtMaterializationTime()
    {
        var query = new CompiledQuery(new RowRunnable((runnable, token) => Rows(runnable, token)));
        var phaseEvents = 0;
        var dataSourceEvents = 0;
        query.PhaseChanged += (_, args) =>
        {
            if (args.Phase == QueryPhase.Select)
                phaseEvents++;
        };
        query.DataSourceProgress += (_, args) =>
        {
            if (args.Phase == DataSourcePhase.RowsRead)
                dataSourceEvents++;
        };

        var table = query.Run(CancellationToken.None);
        Assert.AreEqual(0, phaseEvents);
        Assert.AreEqual(0, dataSourceEvents);

        Assert.AreEqual(1, table.Count());
        Assert.AreEqual(1, phaseEvents);
        Assert.AreEqual(1, dataSourceEvents);
        return;

        static IEnumerable<TestRow> Rows(RowRunnable runnable, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            runnable.RaisePhase(QueryPhase.Select);
            runnable.RaiseDataSourceProgress(DataSourcePhase.RowsRead);
            yield return new TestRow("a");
        }
    }

    private sealed class TrackingLifetimeOwner(Func<bool> releaseObserved) : IDisposable
    {
        public bool DisposedBeforeRelease { get; private set; }

        public bool IsDisposed { get; private set; }

        public void Dispose()
        {
            DisposedBeforeRelease = !releaseObserved();
            IsDisposed = true;
        }
    }

    private class RowRunnable(Func<RowRunnable, CancellationToken, IEnumerable<IReadOnlyRow>> run) : IRowRunnable
    {
        public ISchemaProvider Provider { get; set; } = null!;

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

        public event QueryPhaseEventHandler? PhaseChanged;

        public event DataSourceEventHandler? DataSourceProgress;

        public virtual ResultColumns ResultColumns { get; init; } = new(Columns);

        public virtual IEnumerable<IReadOnlyRow> Stream(QueryRunContext context)
        {
            PhaseChanged = context.PhaseChanged;
            DataSourceProgress = context.DataSourceProgress;
            return run(this, context.CancellationToken);
        }

        public void RaisePhase(QueryPhase phase)
        {
            PhaseChanged?.Invoke(this, new QueryPhaseEventArgs("query", phase));
        }

        public void RaiseDataSourceProgress(DataSourcePhase phase)
        {
            DataSourceProgress?.Invoke(this, new DataSourceEventArgs("query", "source", phase));
        }
    }

    private sealed class TestRow(string value) : Row
    {
        public override void VisitColumns<TVisitor>(ref TVisitor visitor) =>
            TypedColumnVisit.Apply(0, value, ref visitor);

        public override int Count => 1;
    }
}
