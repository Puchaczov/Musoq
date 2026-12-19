using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Runtime.CompilerServices;
using Musoq.Converter.Build;
using Musoq.Runtime;
using Musoq.Schema;
using Musoq.Schema.Optimization;

namespace Musoq.Converter;

public static partial class InstanceCreator
{
    // Distinguish provider types from independent load contexts without rooting their assemblies.
    private static readonly ConditionalWeakTable<Type, object> ProviderTypes = new();

    // Canonically equivalent SQL can share machine code but each exact key owns its bindings.
    private sealed record ExactExecutionCompilation(
        CachedExecutionCompilation Compilation,
        PreparedExecution? Preparation
    );

    private sealed record PreparedExecution(
        ImmutableDictionary<string, SourceExecutionPlan> Plans,
        ImmutableDictionary<string, IReadOnlyDictionary<string, string>> Settings,
        ImmutableDictionary<string, IReadOnlyList<SourceRuntimeSettingDescription>> Descriptions,
        ImmutableArray<ScriptParameterDefinition> Parameters,
        bool QueryScopedRows
    );

    // A new SQL spelling can add an exact binding to an existing executable.
    // Evict the binding alone here. Only the executable cache owns its lifetime.
    private static void StoreExactEntryLocked(
        ExecutionCompilationCacheKey key,
        CachedExecutionCompilation compilation,
        PreparedExecution? preparation
    )
    {
        if (!ExecutionCompilationCache.ContainsKey(key))
        {
            while (ExecutionCompilationCache.Count >= _executionCompilationCacheLimit)
            {
                var coldest = ExecutionCompilationCache.MinBy(pair => pair.Value.Compilation.LastAccessTick);
                ExecutionCompilationCache.TryRemove(coldest.Key, out _);
            }
        }
        ExecutionCompilationCache[key] = new ExactExecutionCompilation(compilation, preparation);
    }

    private static CompilationDependencyIdentity? ReadCompilationIdentity(ISchemaProvider provider) =>
        provider is ICompilationDependencyProvider { CompilationIdentity: { Revision: >= 0 } identity }
        && !string.IsNullOrWhiteSpace(identity.Scope)
            ? identity
            : null;

    private static string IdentityBucket(CompilationDependencyIdentity identity) =>
        FormattableString.Invariant($"versioned:{identity.Scope.Length}:{identity.Scope}:{identity.Revision}");

    private static PreparedExecution? CapturePreparation(
        ExecutionCompilationCacheKey key,
        BuildItems items,
        ISchemaProvider provider
    )
    {
        if (
            key.Identity is null
            || key.Identity != ReadCompilationIdentity(provider)
            || !CanUseExecutionCompilationCache(items)
            || items.DiagnosticContext.Diagnostics.Any()
            || items.SourceRuntimeSettingsBySourceContextId.Values.Any(settings => settings.Count != 0)
            || items.SourceRuntimeSettingDescriptionsBySourceContextId.Values.Any(descriptions =>
                descriptions.Count != 0
            )
        )
            return null;

        var plans = CreateSourceExecutionPlans(items);
        if (
            plans.Values.Any(plan => plan.Properties.Values.Any(value => !IsImmutableValue(value)))
            || items.ScriptParameterDefinitions.Any(parameter => !IsImmutableValue(parameter.DefaultValue))
        )
            return null;

        return new PreparedExecution(
            plans.ToImmutableDictionary(StringComparer.Ordinal),
            items.SourceRuntimeSettingsBySourceContextId.Keys.ToImmutableDictionary(
                id => id,
                _ => (IReadOnlyDictionary<string, string>)ImmutableDictionary<string, string>.Empty,
                StringComparer.Ordinal
            ),
            items.SourceRuntimeSettingDescriptionsBySourceContextId.Keys.ToImmutableDictionary(
                id => id,
                _ => (IReadOnlyList<SourceRuntimeSettingDescription>)Array.Empty<SourceRuntimeSettingDescription>(),
                StringComparer.Ordinal
            ),
            items.ScriptParameterDefinitions.ToImmutableArray(),
            ContainsQueryScopedRowTransfer(items)
        );
    }

    private static bool IsImmutableValue(object? value) =>
        value
            is null
                or string
                or bool
                or char
                or byte
                or sbyte
                or short
                or ushort
                or int
                or uint
                or long
                or ulong
                or float
                or double
                or decimal
                or DateTime
                or DateTimeOffset
                or TimeSpan
                or Guid;
}
