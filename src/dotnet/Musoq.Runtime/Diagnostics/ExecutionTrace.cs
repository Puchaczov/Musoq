using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace Musoq.Runtime.Diagnostics;

internal sealed class ExecutionTrace(object query, string kind)
{
    private sealed record Compilation(Guid Id);

    private static readonly ConditionalWeakTable<object, Compilation> Compilations = new();
    private Guid _id;
    private long _rows;
    private bool _finished;

    internal static void Link(object query, Guid compilationId) =>
        Compilations.AddOrUpdate(query, new Compilation(compilationId));

    internal static IEnumerator<T> Observe<T>(
        IEnumerator<T> reader,
        object query,
        TypedQueryProfileResult<T>? profile = null
    ) =>
        QueryEvents.Log.IsEnabled()
            ? new Reader<T>(reader, new ExecutionTrace(query, profile == null ? "stream" : "profile"), profile)
            : reader;

    internal static IAsyncEnumerator<T> Observe<T>(IAsyncEnumerator<T> reader, object query) =>
        QueryEvents.Log.IsEnabled() ? new AsyncReader<T>(reader, new ExecutionTrace(query, "async")) : reader;

    internal void Start()
    {
        if (_id != Guid.Empty)
            return;

        _id = Guid.NewGuid();
        using var activity = new QueryEvents.Activity(_id);
        QueryEvents.Log.ExecuteStart(
            _id,
            Compilations.TryGetValue(query, out var compilation) ? compilation.Id : Guid.Empty,
            kind
        );
    }

    internal void Row()
    {
        if (++_rows != 1)
            return;

        using var activity = new QueryEvents.Activity(_id);
        QueryEvents.Log.FirstRow(_id);
    }

    internal void Finish(bool completed, Exception? failure = null, QueryProfileSnapshot? profile = null)
    {
        if (_finished || _id == Guid.Empty)
            return;

        _finished = true;
        using var activity = new QueryEvents.Activity(_id);
        if (profile != null)
            Summarize(profile);
        var outcome = failure switch
        {
            OperationCanceledException => "canceled",
            not null => "failed",
            _ => completed ? "completed" : "incomplete",
        };
        QueryEvents.Log.ExecuteStop(_id, outcome, _rows);
    }

    private void Summarize(QueryProfileSnapshot profile)
    {
        foreach (var op in profile.Operators)
        {
            // Profile names and provider metrics may contain user input. Only export catalog IDs and known labels.
            if (
                !op.Id.StartsWith("op", StringComparison.Ordinal)
                || op.Id.Length <= 2
                || op.Id.AsSpan(2).ContainsAnyExceptInRange('0', '9')
            )
                continue;
            var label = op.Name switch
            {
                "HashAdd" or "HashProbe" or "Scan" or "Filter" or "Project" or "Loop" or "Join" or "Emit" => op.Name,
                _ => "other",
            };
            var input = op.HasActualStats ? op.InputRows : -1;
            var output = op.HasActualStats ? op.OutputRows : -1;
            QueryEvents.Log.OperatorSummary(
                _id,
                op.Id,
                label,
                input,
                output,
                label == "HashAdd" ? output : -1,
                label == "HashProbe" ? input : -1
            );
        }

        for (var i = 0; i < profile.Sources.Count; i++)
        {
            var source = profile.Sources[i];
            QueryEvents.Log.SourceSummary(
                _id,
                i,
                source.RowsRead,
                source.RowsProduced > 0 ? source.RowsProduced : -1,
                source.Metrics.TryGetValue("fieldsDecoded", out var fields) ? fields : -1
            );
        }
    }

    private sealed class Reader<T>(IEnumerator<T> inner, ExecutionTrace trace, TypedQueryProfileResult<T>? profile)
        : IEnumerator<T>
    {
        public T Current => inner.Current;
        object? IEnumerator.Current => Current;

        public void Reset() => inner.Reset();

        public bool MoveNext()
        {
            trace.Start();
            try
            {
                if (inner.MoveNext())
                {
                    trace.Row();
                    return true;
                }
                Finish(true);
                return false;
            }
            catch (Exception ex)
            {
                Finish(false, ex);
                throw;
            }
        }

        public void Dispose()
        {
            try
            {
                inner.Dispose();
            }
            catch (Exception ex)
            {
                Finish(false, ex);
                throw;
            }
            Finish(false);
        }

        private void Finish(bool completed, Exception? failure = null) =>
            trace.Finish(completed, failure, profile is { IsFinalized: true } ? profile.Profile : null);
    }

    private sealed class AsyncReader<T>(IAsyncEnumerator<T> inner, ExecutionTrace trace) : IAsyncEnumerator<T>
    {
        public T Current => inner.Current;

        public async ValueTask<bool> MoveNextAsync()
        {
            trace.Start();
            try
            {
                if (await inner.MoveNextAsync().ConfigureAwait(false))
                {
                    trace.Row();
                    return true;
                }
                trace.Finish(true);
                return false;
            }
            catch (Exception ex)
            {
                trace.Finish(false, ex);
                throw;
            }
        }

        public async ValueTask DisposeAsync()
        {
            try
            {
                await inner.DisposeAsync().ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                trace.Finish(false, ex);
                throw;
            }
            trace.Finish(false);
        }
    }
}
