using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Musoq.Schema.DataSources;

namespace Musoq.Runtime;

internal sealed class QueryProgressReporter
{
    private readonly object _gate = new();
    private readonly QueryProgressEventHandler _handler;
    private readonly QueryProgressOptions _options;
    private readonly object _sender;
    private readonly string _queryId;
    private readonly TimeProvider _timeProvider;
    private readonly Dictionary<string, QueryProgressSourceReporter> _sources = new(StringComparer.Ordinal);
    private long _queryRows;
    private long _sequence;
    private int _completed;
    private int _completing;

    public QueryProgressReporter(
        string queryId,
        object sender,
        QueryProgressEventHandler handler,
        QueryProgressOptions options
    )
    {
        ArgumentNullException.ThrowIfNull(sender);
        ArgumentNullException.ThrowIfNull(handler);
        ArgumentNullException.ThrowIfNull(options);

        _queryId = queryId;
        _sender = sender;
        _handler = handler;
        _options = options;
        _timeProvider =
            options.TimeProvider ?? throw new ArgumentException("A time provider is required.", nameof(options));
    }

    public QueryProgressSourceReporter CreateSource(string sourceContextId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceContextId);
        lock (_gate)
        {
            if (_completed == 0 && _completing == 0)
            {
                if (_sources.TryGetValue(sourceContextId, out var existing))
                    return existing;
                var source = new QueryProgressSourceReporter(this, sourceContextId, _timeProvider.GetTimestamp());
                _sources.Add(sourceContextId, source);
                return source;
            }
        }

        var closed = new QueryProgressSourceReporter(this, sourceContextId, 0);
        closed.CloseWithoutFlush();
        return closed;
    }

    public void Complete()
    {
        lock (_gate)
        {
            if (_completed != 0 || _completing != 0)
                return;

            // Freeze registration before releasing the gate to drain active writers.
            _completing = 1;
        }

        try
        {
            foreach (var source in _sources)
                source.Value.CloseAndFlush();
        }
        catch
        {
            lock (_gate)
                _completing = 0;

            throw;
        }

        lock (_gate)
        {
            if (_completed != 0)
                return;

            _completed = 1;
            _completing = 0;
            try
            {
                PublishLocked(sourceContextId: null, sourceRowsProcessed: null, isFinal: true);
            }
            catch
            {
                // Keep completion retryable when a consumer callback fails. The
                // counters and sequence remain monotonic across the retry.
                _completed = 0;
                throw;
            }
        }
    }

    private void PublishLocked(string? sourceContextId, long? sourceRowsProcessed, bool isFinal)
    {
        var sequence = checked(++_sequence);
        _handler(
            _sender,
            new QueryProgressEventArgs(_queryId, sourceContextId, _queryRows, sourceRowsProcessed, sequence, isFinal)
        );
    }

    internal sealed class QueryProgressSourceReporter
    {
        private readonly QueryProgressReporter _owner;
        private readonly string _sourceContextId;
        private long _pending;
        private long _published;
        private long _lastPublishedTimestamp;
        private int _activeWriters;
        private int _closed;

        internal QueryProgressSourceReporter(QueryProgressReporter owner, string sourceContextId, long initialTimestamp)
        {
            _owner = owner;
            _sourceContextId = sourceContextId;
            _lastPublishedTimestamp = initialTimestamp;
        }

        public void Add(long rows)
        {
            if (rows <= 0)
                return;

            if (Volatile.Read(ref _closed) != 0)
                return;

            var shouldFlush = false;
            var flushTimestamp = 0L;
            Interlocked.Increment(ref _activeWriters);
            try
            {
                // The second state check closes the small race between the first
                // check and completion. Completion waits for writers that passed
                // this check before it flushes the pending rows.
                if (Volatile.Read(ref _closed) != 0)
                    return;

                var pending = Interlocked.Add(ref _pending, rows);
                var now = _owner._timeProvider.GetTimestamp();
                var elapsed = _owner._timeProvider.GetElapsedTime(Volatile.Read(ref _lastPublishedTimestamp), now);
                if (pending >= _owner._options.RowsPerUpdate || elapsed >= _owner._options.MinimumInterval)
                {
                    // Flush happens after the writer leaves the completion
                    // barrier. The pending counter is atomic, so a concurrent
                    // flush can safely take ownership of this batch.
                    shouldFlush = true;
                    flushTimestamp = now;
                }
            }
            finally
            {
                Interlocked.Decrement(ref _activeWriters);
            }

            if (shouldFlush)
                FlushCore(flushTimestamp);
        }

        public void Flush()
        {
            WaitForActiveWriters();
            FlushCore(_owner._timeProvider.GetTimestamp());
        }

        public void CloseAndFlush()
        {
            Interlocked.Exchange(ref _closed, 1);
            WaitForActiveWriters();
            FlushCore(_owner._timeProvider.GetTimestamp());
        }

        private void FlushCore(long timestamp)
        {
            if (Volatile.Read(ref _pending) == 0)
                return;

            // Claim and publish under the same gate so completion cannot overtake a concurrent flush.
            lock (_owner._gate)
            {
                var pending = Interlocked.Exchange(ref _pending, 0);
                if (pending == 0)
                    return;

                if (timestamp > _lastPublishedTimestamp)
                    Volatile.Write(ref _lastPublishedTimestamp, timestamp);
                _published = checked(_published + pending);
                _owner._queryRows = checked(_owner._queryRows + pending);
                _owner.PublishLocked(_sourceContextId, _published, isFinal: false);
            }
        }

        internal void CloseWithoutFlush()
        {
            Interlocked.Exchange(ref _closed, 1);
        }

        private void WaitForActiveWriters()
        {
            var spinner = new SpinWait();
            while (Volatile.Read(ref _activeWriters) != 0)
                spinner.SpinOnce();
        }
    }
}

internal sealed class QueryProgressChunkEnumerable<T>(
    IEnumerable<IReadOnlyList<T>> source,
    QueryProgressReporter.QueryProgressSourceReporter reporter
) : IEnumerable<IReadOnlyList<T>>, IRetainedSourceChunks
{
    private readonly IEnumerable<IReadOnlyList<T>> _source = source ?? throw new ArgumentNullException(nameof(source));
    private readonly QueryProgressReporter.QueryProgressSourceReporter _reporter =
        reporter ?? throw new ArgumentNullException(nameof(reporter));

    internal IEnumerable<IReadOnlyList<T>> Source => _source;

    internal void ReportCount(long rows)
    {
        _reporter.Add(rows);
        _reporter.Flush();
    }

    bool IRetainedSourceChunks.RetainsSuppliedChunks =>
        _source is IReadOnlyList<T>[] or IRetainedSourceChunks { RetainsSuppliedChunks: true };

    public IEnumerator<IReadOnlyList<T>> GetEnumerator()
    {
        try
        {
            return new Enumerator(_source.GetEnumerator(), _reporter);
        }
        catch
        {
            _reporter.Flush();
            throw;
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private sealed class Enumerator(
        IEnumerator<IReadOnlyList<T>> inner,
        QueryProgressReporter.QueryProgressSourceReporter reporter
    ) : IEnumerator<IReadOnlyList<T>>
    {
        private int _disposed;

        public IReadOnlyList<T> Current => inner.Current;

        object? IEnumerator.Current => Current;

        public bool MoveNext()
        {
            try
            {
                var moved = inner.MoveNext();
                if (moved)
                    reporter.Add(inner.Current?.Count ?? 0);
                else
                    reporter.Flush();

                return moved;
            }
            catch
            {
                reporter.Flush();
                throw;
            }
        }

        public void Reset() => inner.Reset();

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
                return;

            try
            {
                reporter.Flush();
            }
            finally
            {
                inner.Dispose();
            }
        }
    }
}
