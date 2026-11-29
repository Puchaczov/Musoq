using System.Threading;
using Musoq.Converter.Build;

namespace Musoq.Converter;

public static partial class InstanceCreator
{
    private static void CompleteSemanticCache(
        BuildItems items,
        bool commit,
        CancellationToken? cancellationToken = null
    )
    {
        ArgumentNullException.ThrowIfNull(items);

        try
        {
            if (commit && items.SemanticCachePublication is { } publication)
                SemanticTemplateCache.Commit(publication, cancellationToken ?? items.CancellationToken);
        }
        finally
        {
            items.SemanticCachePublication = null;
        }
    }

    private readonly struct SemanticCacheScope(BuildItems items) : IDisposable
    {
        public void Dispose() => CompleteSemanticCache(items, commit: false);
    }
}
