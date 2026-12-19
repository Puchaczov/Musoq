using System.Collections.Generic;
using System.Threading;
using Musoq.Schema;

namespace Musoq.Runtime;

public partial class CompiledQuery
{
    /// <summary>
    /// Visits values synchronously and stops when the consumer declines another row.
    /// A query compiled with direct consumption can bypass row construction for a supported serial projection.
    /// Other plans deliver the same callbacks through their row stream.
    /// </summary>
    public void Consume<TConsumer>(ref TConsumer consumer, CancellationToken token = default)
        where TConsumer : struct, IQueryValueConsumer
    {
        var (stream, context, description) = CaptureStream(token, null, null);
        consumer.Begin(description?.Columns ?? stream.ResultColumns);
        token.ThrowIfCancellationRequested();
        if (description is null && TryConsume(stream, context, ref consumer))
            return;

        using IEnumerator<IReadOnlyRow> rows = description is null
            ? OpenReader(stream, static (entry, run) => entry.Stream(run), context)
            : OpenReader(description, static (result, _) => result, context);
        while (rows.MoveNext())
        {
            rows.Current.VisitColumns(ref consumer);
            if (!consumer.EndRow())
                return;
            token.ThrowIfCancellationRequested();
        }
    }

    private bool TryConsume<TConsumer>(IRowRunnable stream, QueryExecutionContext context, ref TConsumer consumer)
        where TConsumer : struct, IQueryValueConsumer
    {
        using var cancellation = context.CancellationToken.CanBeCanceled
            ? CancellationTokenSource.CreateLinkedTokenSource(context.CancellationToken)
            : new CancellationTokenSource();
        var guarded = new ConsumerCallbacks<TConsumer>(consumer, cancellation);
        AcquireReader();
        try
        {
            return stream.TryConsume(context.ToRunContext(cancellation.Token), ref guarded);
        }
        catch (Exception failure) when (!guarded.InCallback)
        {
            var converted = ExecutionFailureConverter.Convert("RowEnumeration", failure);
            if (ReferenceEquals(converted, failure))
                throw;
            throw converted;
        }
        finally
        {
            consumer = guarded.Consumer;
            ReleaseReader();
        }
    }

    // Only failures originating in the query are converted into query diagnostics.
    private struct ConsumerCallbacks<TConsumer>(TConsumer consumer, CancellationTokenSource cancellation)
        : IQueryValueConsumer
        where TConsumer : struct, IQueryValueConsumer
    {
        internal TConsumer Consumer = consumer;
        internal bool InCallback;

        public void Visit<T>(int columnIndex, in T value)
        {
            InCallback = true;
            Consumer.Visit(columnIndex, in value);
            InCallback = false;
        }

        public bool EndRow()
        {
            InCallback = true;
            var more = Consumer.EndRow();
            InCallback = false;
            if (!more)
                cancellation.Cancel();
            else
                cancellation.Token.ThrowIfCancellationRequested();
            return more;
        }
    }
}
