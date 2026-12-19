using System.Collections.Generic;
using System.Threading;

namespace Musoq.Runtime;

/// <summary>
///     Runtime contract for generated queries that expose typed rows.
/// </summary>
public interface ITypedRunnable<out TOut> : IQueryRunnable
{
    ResultColumns ResultColumns => new();

    /// <summary>Open the raw row stream for a reader that already owns the execution lifetime.</summary>
    IEnumerable<TOut> Stream(QueryRunContext context) =>
        Run(
            new TypedQueryRunOptions(
                context.CancellationToken,
                context.TypedParameters,
                context.PhaseChanged,
                context.DataSourceProgress,
                context.QueryProgress,
                context.QueryProgressOptions
            )
            {
                DataSourceWarnings = context.DataSourceWarnings,
            }
        );

    IEnumerable<TOut> Run(TypedQueryRunOptions options);

    IEnumerable<TOut> Run(CancellationToken token);
}
