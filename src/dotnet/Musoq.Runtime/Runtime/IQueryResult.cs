using System.Collections.Generic;
using Musoq.Schema;

namespace Musoq.Runtime;

/// <summary>A single execution. Columns are available even if the sequence is empty.</summary>
public interface IQueryResult<out T> : IQueryRows<T>
{
    IReadOnlyList<ISchemaColumn> Columns { get; }
}

/// <summary>A single asynchronous execution with metadata available before the first read.</summary>
/// <remarks>
/// Direct projections can await chunks from an asynchronous provider. Synchronous sources and
/// other operators run inline and may block the caller of MoveNextAsync. Cancellation is cooperative.
/// </remarks>
public interface IAsyncQueryResult<out T> : IAsyncEnumerable<T>
{
    IReadOnlyList<ISchemaColumn> Columns { get; }
}

/// <summary>Generated entry point for a result with an invocation-specific execution context.</summary>
public interface IRowRunnable : IQueryRunnable
{
    ResultColumns ResultColumns { get; }

    IEnumerable<IReadOnlyRow> Stream(QueryRunContext context);

    /// <summary>Returns false without reading when the plan has no direct value entry point.</summary>
    bool TryConsume<TConsumer>(QueryRunContext context, ref TConsumer consumer)
        where TConsumer : struct, IQueryValueConsumer => false;

    IQueryResult<Tables.Row>? Describe(QueryRunContext context) => null;
}

/// <summary>Optional generated entry point for plans that can await provider chunks.</summary>
public interface IAsyncStreamRunnable<out T> : IQueryRunnable
{
    IAsyncEnumerable<T>? StreamAsync(QueryRunContext context);
}
