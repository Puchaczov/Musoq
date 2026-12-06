using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.IR.Planning;
using Musoq.Evaluator.Utils;
using Musoq.Parser;
using Musoq.Schema.Optimization;

namespace Musoq.Converter.Build;

internal static class SourcePlanningDiagnosticReporter
{
    public static void Report(PlanningResult result, PlanningContext context)
    {
        context.CancellationToken.ThrowIfCancellationRequested();
        if (context.Diagnostics is not { } diagnostics)
            return;

        SourceContractDiagnosticReporter.Report(result, context, diagnostics);
        SourceOptimizationDiagnosticReporter.Report(result, context, diagnostics);
    }

    public static Dictionary<string, TextSpan> ResolveSourceSpans(PlanningContext context)
    {
        var spans = new Dictionary<string, TextSpan>(StringComparer.Ordinal);
        foreach (var source in context.SourcePlanRequestsBySource.Keys.Concat(context.UsedSchemaColumns.Keys))
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            if (source.GetInvocationSpan() is { } span)
                spans.TryAdd(source.Id, span);
        }

        return spans;
    }

    public static string FormatSourceTarget(string sourceContextId, SourceIdentity identity)
    {
        if (string.IsNullOrWhiteSpace(identity.SchemaName) || string.IsNullOrWhiteSpace(identity.MethodName))
            return sourceContextId;

        var alias = string.IsNullOrWhiteSpace(identity.Alias) ? string.Empty : $" as {identity.Alias}";
        var id = string.IsNullOrWhiteSpace(identity.SourceContextId) ? sourceContextId : identity.SourceContextId;

        return $"#{identity.SchemaName}.{identity.MethodName}(){alias} [{id}]";
    }
}
