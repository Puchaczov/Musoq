using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Threading;
using Musoq.Runtime.Tables;

namespace Musoq.Runtime.Helpers;

public static class TableProjectionRows
{
    public static IEnumerable<TRow> ProjectRowsSerial<TSource, TRow>(
        IEnumerable<TSource> rows,
        Func<TSource, bool> predicate,
        Func<TSource, TRow> project,
        CancellationToken cancellationToken
    )
        where TRow : Row
    {
        return ProjectionRows.ProjectSerial(rows, predicate, project, cancellationToken);
    }

    public static IEnumerable<TRow> ProjectRowsSerial<TSource, TRow>(
        IEnumerable<IReadOnlyList<TSource>> chunks,
        Func<TSource, TRow> project,
        CancellationToken cancellationToken
    )
        where TRow : Row
    {
        ArgumentNullException.ThrowIfNull(chunks);
        ArgumentNullException.ThrowIfNull(project);
        return new ChunkProjectionRows<TSource, TRow>(chunks, null, project, cancellationToken);
    }

    public static IEnumerable<TRow> ProjectRowsSerial<TSource, TRow>(
        IEnumerable<IReadOnlyList<TSource>> chunks,
        Func<TSource, bool> predicate,
        Func<TSource, TRow> project,
        CancellationToken cancellationToken
    )
        where TRow : Row
    {
        ArgumentNullException.ThrowIfNull(chunks);
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentNullException.ThrowIfNull(project);

        return new ChunkProjectionRows<TSource, TRow>(chunks, predicate, project, cancellationToken);
    }

    public static IEnumerable<TRow> ProjectOptionalRowsSerial<TSource, TRow>(
        IEnumerable<TSource> rows,
        Func<TSource, TRow> project,
        CancellationToken cancellationToken
    )
        where TRow : Row
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(project);

        var index = 0;
        foreach (var row in rows)
        {
            if (cancellationToken.CanBeCanceled && (index++ & 1023) == 0)
                cancellationToken.ThrowIfCancellationRequested();

            var projected = project(row);
            if (projected != null)
                yield return projected;
        }
    }

    public static IEnumerable<TRow> ProjectOptionalRowsSerial<TSource, TRow>(
        IEnumerable<IReadOnlyList<TSource>> chunks,
        Func<TSource, TRow> project,
        CancellationToken cancellationToken
    )
        where TRow : Row
    {
        ArgumentNullException.ThrowIfNull(chunks);
        ArgumentNullException.ThrowIfNull(project);

        return new ChunkProjectionRows<TSource, TRow>(chunks, null, project, cancellationToken, skipNulls: true);
    }

    private sealed class ChunkProjectionRows<TSource, TRow>(
        IEnumerable<IReadOnlyList<TSource>> chunks,
        Func<TSource, bool>? predicate,
        Func<TSource, TRow> project,
        CancellationToken cancellationToken,
        bool skipNulls = false
    ) : IQueryRows<TRow>
        where TRow : Row
    {
        public IEnumerator<TRow> GetEnumerator()
        {
            return Enumerate().GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private bool TryProject(TSource row, [MaybeNullWhen(false)] out TRow result)
        {
            if (predicate != null && !predicate(row))
            {
                result = null;
                return false;
            }

            result = project(row);
            return !skipNulls || result != null;
        }

        private IEnumerable<TRow> Enumerate()
        {
            foreach (var chunk in chunks)
            {
                cancellationToken.ThrowIfCancellationRequested();
                // Iterate only the visible slice. Check cancellation between runs of rejected
                // rows without polling the token or calling a list indexer for every element.
                if (ArrayChunkRows.TryGetSegment(chunk, out var segment))
                {
                    var items = segment.Array!;
                    var index = segment.Offset;
                    var end = index + segment.Count;
                    while (index < end)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        var stop = index + Math.Min(end - index, 1024);
                        while (index < stop)
                        {
                            if (TryProject(items[index++], out var result))
                                yield return result;
                        }
                    }
                    continue;
                }

                // Preserve the original indexer calls and failure order for arbitrary sources.
                for (var index = 0; index < chunk.Count; index++)
                {
                    if ((index & 1023) == 0)
                        cancellationToken.ThrowIfCancellationRequested();
                    if (TryProject(chunk[index], out var result))
                        yield return result;
                }
            }
        }
    }
}
