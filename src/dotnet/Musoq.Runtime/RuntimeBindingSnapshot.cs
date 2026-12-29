using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Musoq.Schema;

namespace Musoq.Runtime;

// Only maps copied here can bypass the per-run copy. A provider can still mutate
// the backing store of an arbitrary IReadOnlyDictionary or ReadOnlyDictionary.
internal static class RuntimeBindingSnapshot
{
    private sealed class Snapshot<T>(Dictionary<string, T> owned) : ReadOnlyDictionary<string, T>(owned)
    {
        internal static Snapshot<T> EmptyMap { get; } = new(new(StringComparer.Ordinal));
    }

    internal static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Settings(
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>? values
    ) =>
        Freeze(
            values,
            static settings => new ReadOnlyDictionary<string, string>(
                new Dictionary<string, string>(settings, StringComparer.Ordinal)
            )
        );

    internal static IReadOnlyDictionary<string, IReadOnlyList<SourceRuntimeSettingDescription>> Descriptions(
        IReadOnlyDictionary<string, IReadOnlyList<SourceRuntimeSettingDescription>>? values
    ) => Freeze(values, static descriptions => Array.AsReadOnly(descriptions.ToArray()));

    internal static IReadOnlyDictionary<string, SourceExecutionPlan> Plans(
        IReadOnlyDictionary<string, SourceExecutionPlan>? values
    ) => Freeze(values, static plan => plan);

    private static IReadOnlyDictionary<string, T> Freeze<T>(IReadOnlyDictionary<string, T>? values, Func<T, T> copy)
    {
        if (values is Snapshot<T> snapshot)
            return snapshot;
        if (values is null || values.Count == 0)
            return Snapshot<T>.EmptyMap;

        var result = new Dictionary<string, T>(values.Count, StringComparer.Ordinal);
        foreach (var pair in values)
            result.Add(pair.Key, copy(pair.Value));
        return new Snapshot<T>(result);
    }
}
