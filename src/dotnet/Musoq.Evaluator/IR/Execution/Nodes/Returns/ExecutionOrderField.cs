using System.Collections.Generic;
using System.Linq;
using Musoq.Targets.Abstractions;

namespace Musoq.Evaluator.IR.Execution;

public sealed record ExecutionOrderField(
    string FieldName,
    int OutputIndex,
    ExecutionTypeRef Type,
    bool Descending,
    Musoq.Runtime.Ordering.NullOrdering NullOrdering = Musoq.Runtime.Ordering.NullOrdering.Default
)
{
    internal static bool AreBuiltIn(IReadOnlyList<ExecutionOrderField> keys) =>
        keys.Count != 0
        && keys.All(static key =>
            key.Type.Descriptor
                is { Kind: ExecutionPortableTypeKind.Primitive, StableName: not "primitive:void" }
                    or {
                        Kind: ExecutionPortableTypeKind.Nullable,
                        Arguments: [{ Kind: ExecutionPortableTypeKind.Primitive }]
                    }
        );

    internal ExecutionOrderField(
        string fieldName,
        int outputIndex,
        Type type,
        bool descending,
        Musoq.Runtime.Ordering.NullOrdering nullOrdering = Musoq.Runtime.Ordering.NullOrdering.Default
    )
        : this(fieldName, outputIndex, ExecutionClrBindingFactory.FromClr(type), descending, nullOrdering) { }
}
