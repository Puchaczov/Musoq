using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Musoq.Targets.CSharpClr;

public sealed partial class ExecutionCSharpRenderer
{
    private static Dictionary<int, string> CreateStoredRowsCacheNames(
        ExecutionBlock block,
        IReadOnlyDictionary<int, TypedStoredTableResult> slots
    )
    {
        var recursiveTableIndexes = ExecutionIrAnalysis
            .CollectNodes<ExecutionRecursiveCte>(block)
            .Select(static recursive => recursive.TableIndex)
            .ToHashSet();
        var singleStoreIndexes = CollectStoredTableIndexes(block)
            .GroupBy(static index => index)
            .Where(group => group.Count() == 1 && !recursiveTableIndexes.Contains(group.Key))
            .Select(static group => group.Key)
            .ToHashSet();

        return CollectStoredTableRowsIndexes(block)
            .GroupBy(static index => index)
            .Where(group =>
                group.Count() > 1
                && singleStoreIndexes.Contains(group.Key)
                && !(slots.TryGetValue(group.Key, out var slot) && slot.NumericConsumer is StoredNumericConsumers)
            )
            .ToDictionary(
                static group => group.Key,
                static group =>
                    CreateIdentifierCandidate($"__storedTable{group.Key.ToString(CultureInfo.InvariantCulture)}Rows", 0)
            );
    }

    private static IEnumerable<int> CollectStoredTableRowsIndexes(ExecutionBlock block)
    {
        return ExecutionIrAnalysis
            .CollectExpressions<ExecutionStoredTableRows>(block)
            .Select(static storedRows => storedRows.TableIndex);
    }

    private static TResult RenderWithStoredRowsCacheScope<TResult>(ExecutionRenderContext context, Func<TResult> render)
    {
        var session = context.Session;
        if (session.StoredRowsCacheNames.Count == 0)
            return render();

        var previousCaches = session.DeclaredStoredRowsCaches;
        var previousScope = session.StoredRowsCacheScope;
        session.DeclaredStoredRowsCaches = new Dictionary<int, string>(previousCaches);
        session.StoredRowsCacheScope = ++session.StoredRowsCacheScopeCount;
        try
        {
            return render();
        }
        finally
        {
            session.DeclaredStoredRowsCaches = previousCaches;
            session.StoredRowsCacheScope = previousScope;
        }
    }

    private static string DeclareStoredRowsCache(int tableIndex, string baseName, ExecutionRenderContext context)
    {
        var session = context.Session;
        var name =
            session.StoredRowsCacheScope == 0
                ? baseName
                : $"{baseName}{session.StoredRowsCacheScope.ToString(CultureInfo.InvariantCulture)}";
        session.DeclaredStoredRowsCaches.Add(tableIndex, name);
        return name;
    }
}
