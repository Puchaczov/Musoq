using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.Loader;
using System.Threading;
using Microsoft.Extensions.Logging;
using Musoq.Runtime.Tables;
using Musoq.Schema;

namespace Musoq.Evaluator;

public class RunnableDebugDecorator(
    IRowRunnable runnable,
    AssemblyLoadContext assemblyLoadContext,
    params string[] filesToDelete
) : IRowRunnable, IAsyncStreamRunnable<IReadOnlyRow>, IDisposable, IProfiledRunnable, IQueryProgressSource
{
    public ISchemaProvider Provider
    {
        get => runnable.Provider;
        set => runnable.Provider = value;
    }

    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> SourceRuntimeSettingsBySourceContextId
    {
        get => runnable.SourceRuntimeSettingsBySourceContextId;
        set => runnable.SourceRuntimeSettingsBySourceContextId = value;
    }

    public IReadOnlyDictionary<
        string,
        IReadOnlyList<SourceRuntimeSettingDescription>
    > SourceRuntimeSettingDescriptionsBySourceContextId
    {
        get => runnable.SourceRuntimeSettingDescriptionsBySourceContextId;
        set => runnable.SourceRuntimeSettingDescriptionsBySourceContextId = value;
    }

    public IReadOnlyDictionary<string, SourceExecutionPlan> SourceExecutionPlans
    {
        get => runnable.SourceExecutionPlans;
        set => runnable.SourceExecutionPlans = value;
    }

    public ILogger Logger
    {
        get => runnable.Logger;
        set => runnable.Logger = value;
    }

    public event QueryPhaseEventHandler PhaseChanged
    {
        add => runnable.PhaseChanged += value;
        remove => runnable.PhaseChanged -= value;
    }

    public event DataSourceEventHandler DataSourceProgress
    {
        add => runnable.DataSourceProgress += value;
        remove => runnable.DataSourceProgress -= value;
    }

    public event QueryProgressEventHandler QueryProgress
    {
        add
        {
            if (runnable is IQueryProgressSource progressSource)
                progressSource.QueryProgress += value;
        }
        remove
        {
            if (runnable is IQueryProgressSource progressSource)
                progressSource.QueryProgress -= value;
        }
    }

    private int _cleanedUp;

    public ResultColumns ResultColumns => runnable.ResultColumns;

    public IEnumerable<IReadOnlyRow> Stream(QueryRunContext context) => runnable.Stream(context);

    public IAsyncEnumerable<IReadOnlyRow>? StreamAsync(QueryRunContext context) =>
        (runnable as IAsyncStreamRunnable<IReadOnlyRow>)?.StreamAsync(context);

    public IQueryResult<Row>? Describe(QueryRunContext context) => runnable.Describe(context);

    public ResultColumns ProfileColumns =>
        runnable is IProfiledRunnable profiled
            ? profiled.ProfileColumns
            : throw new InvalidOperationException("Query was not compiled with profiling instrumentation.");

    public IEnumerable<Row> RunWithProfile(
        QueryRunContext context,
        Musoq.Runtime.Diagnostics.QueryProfileRecorder profileRecorder
    )
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(profileRecorder);
        return runnable is IProfiledRunnable profiled
            ? profiled.RunWithProfile(context, profileRecorder)
            : throw new InvalidOperationException("Query was not compiled with profiling instrumentation.");
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _cleanedUp, 1) != 0)
            return;

        assemblyLoadContext.Unload();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        foreach (var path in filesToDelete)
        {
            var file = new FileInfo(path);

            try
            {
                if (file.Exists)
                    file.Delete();
            }
            catch (UnauthorizedAccessException)
            {
                Debug.WriteLine("File is in use. Cannot delete it.");
            }
        }
    }
}
