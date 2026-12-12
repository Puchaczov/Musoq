using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Reflection;
using Musoq.Schema;
using Musoq.Schema.Reflection;
using Musoq.Schema.StructuralInputs;

namespace Musoq.Evaluator.Visitors;

/// <summary>
///     Metadata for a complete CTE relation used as a datasource argument. A relation
///     binding is deliberately separate from an ordinary expression so a failed
///     structural conversion can never fall back to a scalar or string argument.
/// </summary>
internal sealed record CteRelationBinding(
    string Name,
    IReadOnlyList<ISchemaColumn> Columns,
    CteRelationShape Shape,
    Type? ScalarType = null
);

/// <summary>
///     Canonical mapping from source argument expressions to one datasource signature.
///     Slots refer to the original argument list by index so AST rewrites do not leave
///     stale expression references inside the binding.
/// </summary>
internal sealed record BoundSchemaArgument(
    int ParameterIndex,
    int? SourceArgumentIndex,
    object? DefaultValue,
    CteRelationBinding? Relation = null,
    StructuralConstructionPlan? ConstructionPlan = null
)
{
    public bool UsesDefault => SourceArgumentIndex is null && Relation is null;

    public bool UsesRelation => Relation is not null;
}

internal sealed class BoundSchemaInvocation
{
    public BoundSchemaInvocation(
        SchemaSourceSignature signature,
        IEnumerable<BoundSchemaArgument> arguments,
        bool usesNamedArguments,
        int overloadIndex = 0
    )
    {
        Signature = signature;
        Arguments = arguments.ToImmutableArray();
        UsesNamedArguments = usesNamedArguments;
        OverloadIndex = overloadIndex;
    }

    public SchemaSourceSignature Signature { get; }

    public ImmutableArray<BoundSchemaArgument> Arguments { get; }

    public bool UsesNamedArguments { get; }

    public int OverloadIndex { get; }

    public bool HasDefaults => Arguments.Any(static argument => argument.UsesDefault);

    public bool HasRelations => Arguments.Any(static argument => argument.UsesRelation);
}
