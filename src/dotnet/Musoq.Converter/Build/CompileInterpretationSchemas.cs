using System.Threading;
using Musoq.Evaluator;
using Musoq.Evaluator.Visitors;
using Musoq.Evaluator.Visitors.Helpers.InterpretationSchemaDependencyGraph;
using Musoq.Runtime;

namespace Musoq.Converter.Build;

/// <summary>
///     Build chain step that extracts interpretation schema definitions from the query
///     and generates interpreter source code for inclusion in the main assembly.
/// </summary>
public class CompileInterpretationSchemas(BuildChain successor) : BuildChain(successor)
{
    public override void Build(BuildItems items)
    {
        ArgumentNullException.ThrowIfNull(items);
        items.CancellationToken.ThrowIfCancellationRequested();

        var phase = EvaluatorPerformanceTelemetry.BeginPhase("interpretation-schema");
        try
        {
            var queryTree = items.RawQueryTree;

            var partition = InterpretationSchemaPartition.Create(queryTree);
            items.CancellationToken.ThrowIfCancellationRequested();
            var usedRegistry = partition.HasDefinitions
                ? DeadInterpretationSchemaEliminator.Eliminate(partition.UsageTree, partition.Registry).ResultRegistry
                : partition.Registry;
            items.CancellationToken.ThrowIfCancellationRequested();

            if (usedRegistry.Count > 0)
            {
                // Register nominal types before binding. Emit eligible readers only once,
                // after physical planning has selected the required entry points.
                if (Successor is TransformTree && PlannedInterpretationReaders.CanDeferGeneration(usedRegistry))
                {
                    foreach (var registration in usedRegistry.Schemas)
                        registration.GeneratedTypeName = InterpretationCSharpNames.Qualified(registration.Name);
                }
                else
                    items.InterpreterSourceCode = GenerateInterpreterSourceCode(
                        usedRegistry,
                        items.CompilationOptions.InterpretationLimits,
                        items.CancellationToken
                    );
            }

            if (partition.HasDefinitions)
                items.RawQueryTree = partition.QueryWithoutDefinitions;

            items.SchemaRegistry = usedRegistry;
            items.CancellationToken.ThrowIfCancellationRequested();
        }
        finally
        {
            phase.Dispose();
        }

        Successor?.Build(items);
    }

    private static string? GenerateInterpreterSourceCode(
        SchemaRegistry registry,
        InterpretationExecutionLimits limits,
        CancellationToken cancellationToken
    )
    {
        var codeGenerator = new InterpreterCodeGenerator(registry, limits);
        var sourceCode = codeGenerator.GenerateAll();
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(sourceCode) || !sourceCode.Contains("class", StringComparison.Ordinal))
            return null;

        foreach (var registration in registry.Schemas)
        {
            cancellationToken.ThrowIfCancellationRequested();
            registration.GeneratedTypeName = InterpretationCSharpNames.Qualified(registration.Name);
        }

        return sourceCode;
    }
}
