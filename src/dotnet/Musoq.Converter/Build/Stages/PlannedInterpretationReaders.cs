using System.Linq;
using Musoq.Evaluator;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Planning;
using Musoq.Evaluator.Visitors;
using Musoq.Runtime;

namespace Musoq.Converter.Build;

internal static class PlannedInterpretationReaders
{
    internal static bool CanDeferGeneration(SchemaRegistry registry) =>
        InterpretationFieldReaderPlan.StandaloneCaptureSchema(registry) is not null
        || BinaryProjectionReader.CanDeferGeneration(registry);

    internal static string? Generate(
        SchemaRegistry? registry,
        InterpretationExecutionLimits limits,
        PhysicalNode? physical
    )
    {
        if (registry is not { Count: > 0 } || physical is null)
            return null;
        var readers = InterpretationFieldReaderPlan.Collect(physical).Distinct().ToArray();
        var freshTypes = BinaryProjectionReader.RequiredTypes(physical).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (readers.Length == 0 && freshTypes.Count == 0 && !CanDeferGeneration(registry))
            return null;
        var generator = new InterpreterCodeGenerator(registry, limits);
        var scalarRows =
            freshTypes.Count == 0
                ? null
                : InterpretationFieldReaderPlan
                    .ScalarRowSchemas(physical, registry)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return generator.GenerateAll(InterpretationCSharpNames.Namespace, readers, freshTypes, scalarRows);
    }
}
