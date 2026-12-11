using System.Threading;
using Musoq.Evaluator;
using Musoq.Evaluator.IR.Planning;
using Musoq.Evaluator.Visitors;
using Musoq.Evaluator.Visitors.Helpers.InterpretationSchemaDependencyGraph;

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
                // The planner knows which capture slots are consumed. Register the nominal type
                // now and emit this reader once, with its projection, after physical planning.
                if (
                    Successor is TransformTree
                    && InterpretationFieldReaderPlan.StandaloneCaptureSchema(usedRegistry) is { } capture
                )
                    usedRegistry.Schemas[0].GeneratedTypeName = InterpretationCSharpNames.Qualified(capture.Name);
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
