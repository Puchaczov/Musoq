using System.Collections.Generic;
using System.Linq;

namespace Musoq.Evaluator.IR.Planning;

internal sealed record CteSidecarIndexSpec(
    string CteName,
    CteSidecarIndexKind Kind,
    string[] KeyColumns,
    Type KeyType,
    int IndexSlot
)
{
    public static IEqualityComparer<CteSidecarIndexSpec> ReuseComparer { get; } = new IndexComparer();

    public bool Matches(CteSidecarIndexKind kind, Type keyType, string[] keyColumns) =>
        Kind == kind && KeyType == keyType && KeyColumns.SequenceEqual(keyColumns, StringComparer.OrdinalIgnoreCase);

    private sealed class IndexComparer : IEqualityComparer<CteSidecarIndexSpec>
    {
        public bool Equals(CteSidecarIndexSpec? x, CteSidecarIndexSpec? y) =>
            ReferenceEquals(x, y)
            || (
                x != null
                && y != null
                && StringComparer.OrdinalIgnoreCase.Equals(x.CteName, y.CteName)
                && x.Matches(y.Kind, y.KeyType, y.KeyColumns)
            );

        public int GetHashCode(CteSidecarIndexSpec spec)
        {
            var hash = new HashCode();
            hash.Add(spec.CteName, StringComparer.OrdinalIgnoreCase);
            hash.Add(spec.Kind);
            hash.Add(spec.KeyType);
            foreach (var column in spec.KeyColumns)
                hash.Add(column, StringComparer.OrdinalIgnoreCase);
            return hash.ToHashCode();
        }
    }
}
