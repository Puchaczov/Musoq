using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Musoq.Evaluator;
using Musoq.Evaluator.IR.Planning;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;
using Musoq.Schema.Optimization;

namespace Musoq.Converter.Build;

internal static class SourceContractDiagnosticReporter
{
    public static void Report(
        PlanningResult planningResult,
        PlanningContext planningContext,
        DiagnosticContext diagnosticContext
    )
    {
        ArgumentNullException.ThrowIfNull(planningResult);
        ArgumentNullException.ThrowIfNull(diagnosticContext);

        var warningCollector = new global::Musoq.Schema.Diagnostics.DataSourceWarningCollector();
        foreach (
            var source in planningResult.Properties.SourcePlanResultsBySourceId.OrderBy(
                item => item.Key,
                StringComparer.Ordinal
            )
        )
        {
            var identity = source.Value.ExecutionPlan.Identity;
            var reports = source.Value.ReportedDiagnostics.Select(report => (Report: report, Operation: "plan"));
            if (planningResult.Properties.SourceDescriptorsBySourceId.TryGetValue(source.Key, out var descriptor))
                reports = descriptor
                    .ReportedDiagnostics.Select(report => (Report: report, Operation: "describe"))
                    .Concat(reports);
            foreach (var (report, operation) in reports)
            {
                if (report.Severity == global::Musoq.Schema.Diagnostics.DataSourceDiagnosticSeverity.Warning)
                    warningCollector.ForSource(identity, operation)(report);
                else
                    diagnosticContext.AddRange([
                        report
                            .ToDiagnostic()
                            .WithArgument("schema", identity.SchemaName)
                            .WithArgument("source", identity.MethodName)
                            .WithArgument("alias", identity.Alias)
                            .WithArgument("sourceContextId", source.Key)
                            .WithArgument("operation", operation),
                    ]);
            }
        }
        diagnosticContext.AddRange(warningCollector.Snapshot());
        var reported = new HashSet<SourceContractDiagnosticKey>();
        Dictionary<string, TextSpan>? sourceSpans = null;
        foreach (var candidate in CollectDiagnostics(planningResult))
        {
            if (candidate.Diagnostic.Severity == SourceContractDiagnosticSeverity.Info)
                continue;

            var key = new SourceContractDiagnosticKey(
                candidate.SourceContextId,
                candidate.Diagnostic.Severity,
                candidate.Diagnostic.Code,
                candidate.Diagnostic.ColumnName,
                candidate.Diagnostic.ModifierKey,
                candidate.Diagnostic.Message
            );

            if (!reported.Add(key))
                continue;

            var message = CreateMessage(candidate.SourceContextId, candidate.SourcePlan, candidate.Diagnostic);
            var span = ResolveDeclaredSpan(planningResult, candidate);
            if (
                span is null
                && string.IsNullOrWhiteSpace(candidate.Diagnostic.ColumnName)
                && string.IsNullOrWhiteSpace(candidate.Diagnostic.ModifierKey)
            )
            {
                sourceSpans ??= SourcePlanningDiagnosticReporter.ResolveSourceSpans(planningContext);
                if (sourceSpans.TryGetValue(candidate.SourceContextId, out var invocationSpan))
                    span = invocationSpan;
            }
            if (candidate.Diagnostic.Severity == SourceContractDiagnosticSeverity.Error)
            {
                if (span.HasValue)
                {
                    diagnosticContext.ReportError(DiagnosticCode.MQ3071_SourceContractError, message, span.Value);
                }
                else
                {
                    diagnosticContext.ReportError(DiagnosticCode.MQ3071_SourceContractError, message);
                }

                continue;
            }

            if (span.HasValue)
            {
                diagnosticContext.ReportWarning(DiagnosticCode.MQ5013_SourceContractWarning, message, span.Value);
            }
            else
            {
                diagnosticContext.ReportWarning(DiagnosticCode.MQ5013_SourceContractWarning, message);
            }
        }
    }

    private static TextSpan? ResolveDeclaredSpan(
        PlanningResult planningResult,
        SourceContractDiagnosticCandidate candidate
    )
    {
        if (
            !planningResult.Properties.SourceContractDiagnosticLocationsBySourceId.TryGetValue(
                candidate.SourceContextId,
                out var locations
            )
        )
        {
            return null;
        }

        if (
            locations.TryGetModifierSpan(
                candidate.Diagnostic.ColumnName,
                candidate.Diagnostic.ModifierKey,
                out var modifierSpan
            )
        )
        {
            return modifierSpan;
        }

        if (locations.TryGetColumnSpan(candidate.Diagnostic.ColumnName, out var columnSpan))
            return columnSpan;

        return null;
    }

    private static IEnumerable<SourceContractDiagnosticCandidate> CollectDiagnostics(PlanningResult planningResult)
    {
        foreach (
            var sourcePlan in planningResult.Properties.SourcePlanResultsBySourceId.OrderBy(
                static entry => entry.Key,
                StringComparer.Ordinal
            )
        )
        {
            foreach (
                var diagnostic in sourcePlan
                    .Value.ContractDiagnostics.OrderBy(static diagnostic => diagnostic.Origin, StringComparer.Ordinal)
                    .ThenBy(static diagnostic => diagnostic.Code, StringComparer.Ordinal)
                    .ThenBy(static diagnostic => diagnostic.ColumnName, StringComparer.Ordinal)
                    .ThenBy(static diagnostic => diagnostic.ModifierKey, StringComparer.Ordinal)
                    .ThenBy(static diagnostic => diagnostic.Message, StringComparer.Ordinal)
            )
            {
                yield return new SourceContractDiagnosticCandidate(sourcePlan.Key, sourcePlan.Value, diagnostic);
            }
        }
    }

    private static string CreateMessage(
        string sourceContextId,
        SourcePlanResult sourcePlan,
        SourceContractDiagnostic diagnostic
    )
    {
        var details = new[]
        {
            string.IsNullOrWhiteSpace(diagnostic.Origin) ? null : $"origin={diagnostic.Origin}",
            string.IsNullOrWhiteSpace(diagnostic.Code) ? null : $"sourceCode={diagnostic.Code}",
            string.IsNullOrWhiteSpace(diagnostic.ColumnName) ? null : $"column={diagnostic.ColumnName}",
            string.IsNullOrWhiteSpace(diagnostic.ModifierKey) ? null : $"modifier={diagnostic.ModifierKey}",
        }
            .Where(static part => part != null)
            .ToArray();
        var detailText = details.Length == 0 ? string.Empty : $" ({string.Join(", ", details)})";
        var severity = diagnostic.Severity.ToString().ToLowerInvariant();

        return string.Create(
            CultureInfo.InvariantCulture,
            $"Source contract {severity} for {SourcePlanningDiagnosticReporter.FormatSourceTarget(sourceContextId, sourcePlan.ExecutionPlan.Identity)}: {diagnostic.Message}{detailText}"
        );
    }

    private sealed record SourceContractDiagnosticCandidate(
        string SourceContextId,
        SourcePlanResult SourcePlan,
        SourceContractDiagnostic Diagnostic
    );

    private readonly record struct SourceContractDiagnosticKey(
        string SourceContextId,
        SourceContractDiagnosticSeverity Severity,
        string? Code,
        string? ColumnName,
        string? ModifierKey,
        string Message
    );
}
