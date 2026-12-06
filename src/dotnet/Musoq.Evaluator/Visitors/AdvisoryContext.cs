using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Nodes;
using Musoq.Schema;

namespace Musoq.Evaluator.Visitors;

internal sealed class SemanticAdvisoryContext
{
    private readonly HashSet<DiagnosticKey> _reported = [];
    private Dictionary<(string Alias, string Name), bool>? _stableColumns;
    private PredicateConstantResolver? _constants;

    public SemanticAdvisoryContext(
        RootNode query,
        SemanticMetadataSnapshot metadata,
        DiagnosticContext diagnosticContext,
        RootNode? sourceQuery = null,
        RootNode? authoredQuery = null,
        CancellationToken cancellationToken = default,
        bool enableQueryIntentHints = false
    )
    {
        Query = query;
        SourceQuery = sourceQuery ?? query;
        AuthoredQuery = authoredQuery ?? SourceQuery;
        Metadata = metadata;
        Diagnostics = diagnosticContext;
        CancellationToken = cancellationToken;
        EnableQueryIntentHints = enableQueryIntentHints;
        Literals = new LiteralOriginResolver(query, diagnosticContext.SourceText);
    }

    public RootNode Query { get; }

    public RootNode SourceQuery { get; }

    public RootNode AuthoredQuery { get; }

    public SemanticMetadataSnapshot Metadata { get; }

    public DiagnosticContext Diagnostics { get; }

    public LiteralOriginResolver Literals { get; }

    public CancellationToken CancellationToken { get; }

    public bool EnableQueryIntentHints { get; }

    public PredicateConstantResolver Constants => _constants ??= new PredicateConstantResolver(Query);

    public void ThrowIfCancellationRequested() => CancellationToken.ThrowIfCancellationRequested();

    public bool IsStableColumn(AccessColumnNode column)
    {
        _stableColumns ??= CaptureColumnStability();
        return _stableColumns.TryGetValue((column.Alias, column.Name), out var stable) && stable;
    }

    private Dictionary<(string Alias, string Name), bool> CaptureColumnStability()
    {
        var columns = new Dictionary<(string Alias, string Name), bool>();
        foreach (var (source, fields) in Metadata.InferredColumns)
            AddColumns(source.Alias, fields);
        foreach (var (alias, fields) in Metadata.InferredColumnsByAlias)
            AddColumns(alias, fields);
        return columns;

        void AddColumns(string alias, IReadOnlyList<ISchemaColumn> fields)
        {
            foreach (var field in fields)
            {
                var key = (alias, field.ColumnName);
                var stable = field.Stability == ColumnStability.Stable;
                if (!columns.TryAdd(key, stable) && !stable)
                    columns[key] = false;
            }
        }
    }

    public void Report(DiagnosticCode code, string message, TextSpan span, AdvisoryGuidance guidance)
    {
        if (span.IsEmpty || !_reported.Add(new DiagnosticKey(code, span.Start, span.End, guidance.Rule)))
            return;

        var metadata = ErrorMetadataCatalog.Get(code);
        var diagnostic = new Diagnostic(
            code,
            ErrorCatalog.GetDefaultSeverity(code),
            message,
            SourceLocation.None,
            suggestedFixes: [DiagnosticAction.Suggestion(guidance.Repair)],
            explanation: guidance.Explanation ?? metadata?.Explanation,
            docsReference: metadata?.DocsReference,
            phase: metadata?.Phase
        ).WithSourceContext(Diagnostics.SourceText, span);
        if (guidance.Rule is { } rule)
            diagnostic = diagnostic.WithArgument("rule", rule);
        if (guidance.Related is { } related && !related.Span.IsEmpty)
        {
            var location = Diagnostics.SourceText?.GetLocations(related.Span);
            if (location is { } known)
                diagnostic = diagnostic.WithRelatedLocation(
                    new DiagnosticRelatedLocation(known.Start, known.End, related.Message)
                );
        }
        Diagnostics.AddRange([diagnostic]);
    }

    public void Report(DiagnosticCode code, string message, TextSpan span)
    {
        if (!_reported.Add(new DiagnosticKey(code, span.Start, span.End)))
            return;

        if (
            Diagnostics.Warnings.Any(diagnostic =>
                diagnostic.Code == code && diagnostic.Span.Start == span.Start && diagnostic.Span.End == span.End
            )
        )
            return;

        Diagnostics.ReportWarning(code, message, span);
    }

    public void ReportError(DiagnosticCode code, string message, TextSpan span)
    {
        if (!_reported.Add(new DiagnosticKey(code, span.Start, span.End)))
            return;

        if (
            Diagnostics.Diagnostics.Any(diagnostic =>
                diagnostic.Code == code && diagnostic.Span.Start == span.Start && diagnostic.Span.End == span.End
            )
        )
            return;

        Diagnostics.ReportError(code, message, span);
    }

    private readonly record struct DiagnosticKey(DiagnosticCode Code, int Start, int End, string? Rule = null);
}

internal readonly record struct AdvisoryGuidance(
    string Repair,
    string? Rule = null,
    string? Explanation = null,
    AdvisoryRelatedSpan? Related = null
);

internal readonly record struct AdvisoryRelatedSpan(TextSpan Span, string Message);
