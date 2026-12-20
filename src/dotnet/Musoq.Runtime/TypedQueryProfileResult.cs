using System.Collections;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;
using Musoq.Runtime.Diagnostics;
using Musoq.Runtime.Tables;
using Musoq.Schema;

namespace Musoq.Runtime;

/// <summary>Statistics become available once the single reader finishes, fails or is disposed.</summary>
public class TypedQueryProfileResult<TOut>
{
    private QueryProfileSnapshot? _profile;
    private string? _profileText;

    internal TypedQueryProfileResult(
        IReadOnlyList<ISchemaColumn> columns,
        string? queryId,
        Func<QueryProfileRecorder, IEnumerator<Row>> open,
        Func<Row, TOut> project,
        bool emitTelemetry,
        IDisposable? owned,
        object query
    )
    {
        var reader = new Reader(this, queryId, open, project, emitTelemetry, owned);
        Rows = new ProfileRows(columns, ExecutionTrace.Observe(reader, query, this));
    }

    public IQueryResult<TOut> Rows { get; }
    public bool IsFinalized => Volatile.Read(ref _profile) != null;
    public bool IsSourceExecutionComplete => IsComplete;
    public bool IsComplete { get; private set; }
    public long RowCount { get; private set; }
    public Exception? Exception { get; private set; }
    public QueryProfileSnapshot Profile =>
        Volatile.Read(ref _profile)
        ?? throw new InvalidOperationException(
            "Query profile is available only after row enumeration completes, is disposed, or fails."
        );
    public string ProfileText => _profileText ??= QueryProfileTextPrinter.Print(Profile);

    private sealed class ProfileRows(IReadOnlyList<ISchemaColumn> columns, IEnumerator<TOut> reader)
        : IQueryResult<TOut>
    {
        private IEnumerator<TOut>? _reader = reader;
        public IReadOnlyList<ISchemaColumn> Columns => columns;

        public IEnumerator<TOut> GetEnumerator() =>
            Interlocked.Exchange(ref _reader, null)
            ?? throw new InvalidOperationException("Profile result rows can be enumerated only once.");

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    private sealed class Reader(
        TypedQueryProfileResult<TOut> owner,
        string? queryId,
        Func<QueryProfileRecorder, IEnumerator<Row>> open,
        Func<Row, TOut> project,
        bool emitTelemetry,
        IDisposable? owned
    ) : IEnumerator<TOut>
    {
        private QueryProfileRecorder? _recorder;
        private IEnumerator<Row>? _source;
        private bool _finished;
        public TOut Current { get; private set; } = default!;
        object? IEnumerator.Current => Current;

        public bool MoveNext()
        {
            if (_finished)
                return false;
            try
            {
                _source ??= open(_recorder = new QueryProfileRecorder(queryId: queryId));
                if (_source.MoveNext())
                {
                    Current = project(_source.Current);
                    owner.RowCount++;
                    return true;
                }
            }
            catch (Exception ex)
            {
                Finish(false, ex);
                throw;
            }
            Finish(true, null);
            return false;
        }

        public void Reset() => throw new NotSupportedException();

        public void Dispose() => Finish(false, null);

        private void Finish(bool completed, Exception? primary)
        {
            if (_finished)
                return;
            _finished = true;
            Current = default!;
            var error = primary;
            if (primary != null)
                _recorder?.RecordActiveOperatorException(primary, 0);
            Release(_source, "Profile.Reader", ref error);
            _recorder?.DisposeActiveOperatorScopes(0);
            Release(owned, "Profile.Query", ref error);
            owner.Exception = error;
            owner.IsComplete = completed && error == null;
            var snapshot = (_recorder ?? new QueryProfileRecorder(queryId: queryId)).CreateSnapshot();
            if (!owner.IsComplete)
                snapshot = snapshot with { IsComplete = false };
            Volatile.Write(ref owner._profile, snapshot);
            if (emitTelemetry)
                QueryProfileTelemetry.Emit(snapshot);
            if (primary == null && error != null)
                ExceptionDispatchInfo.Throw(error);
        }

        private static void Release(IDisposable? resource, string key, ref Exception? error)
        {
            try
            {
                resource?.Dispose();
            }
            catch (Exception cleanup)
            {
                if (error == null)
                    error = cleanup;
                else
                    error.Data[key] = cleanup;
            }
        }
    }
}
