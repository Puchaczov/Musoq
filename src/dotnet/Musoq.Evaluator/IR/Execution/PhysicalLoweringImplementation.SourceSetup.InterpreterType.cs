using Musoq.Evaluator.Helpers;
using Musoq.Evaluator.IR.Physical.Nodes;

namespace Musoq.Evaluator.IR.Execution;

internal sealed partial class PhysicalLoweringImplementation
{
    private string ResolveInterpreterTypeName(PhysicalInterpretSourceNode interpret)
    {
        if (interpret.FieldReader is { } reader)
            return reader.TypeName;
        if (
            _schemaRegistry != null
            && _schemaRegistry.TryGetSchema(interpret.SchemaName, out var registration)
            && registration != null
        )
        {
            if (!string.IsNullOrWhiteSpace(registration.GeneratedTypeName))
                return registration.GeneratedTypeName;

            if (registration.GeneratedType != null)
                return Musoq.Runtime.RuntimeTypeNames.GetCastableType(registration.GeneratedType);
        }

        if (interpret.ResultType != typeof(object) && !IsRowSourceType(interpret.ResultType))
            return Musoq.Runtime.RuntimeTypeNames.GetCastableType(interpret.ResultType);

        throw new NotSupportedException(
            $"Execution IR interpret-source lowering cannot resolve interpreter type for schema '{interpret.SchemaName}'."
        );
    }
}
