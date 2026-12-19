using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.Extensions.Logging;
using Musoq.Evaluator;
using Musoq.Evaluator.Diagnostics;
using Musoq.Evaluator.IR.Execution;
using Musoq.Runtime;
using Musoq.Runtime.Diagnostics;
using Musoq.Runtime.Tables;
using Musoq.Schema;
using Musoq.Schema.Optimization;

namespace Musoq.Converter.Diagnostics;

internal sealed class DiagnosticSqlCommandRunnable(
    DiagnosticSqlCommandKind kind,
    CompiledQuery innerQuery,
    ExecutionPlanOperatorCatalog? operatorCatalog = null
) : IRowRunnable, IDisposable, IParameterizedRunnable, ITypedParameterizedRunnable
{
    public ISchemaProvider Provider { get; set; } = null!;

    public IReadOnlyDictionary<
        string,
        IReadOnlyDictionary<string, string>
    > SourceRuntimeSettingsBySourceContextId { get; set; } =
        new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal);

    public IReadOnlyDictionary<
        string,
        IReadOnlyList<SourceRuntimeSettingDescription>
    > SourceRuntimeSettingDescriptionsBySourceContextId { get; set; } =
        new Dictionary<string, IReadOnlyList<SourceRuntimeSettingDescription>>(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, SourceExecutionPlan> SourceExecutionPlans { get; set; } =
        new Dictionary<string, SourceExecutionPlan>(StringComparer.Ordinal);

    public ILogger Logger { get; set; } = null!;

    public TypedParameterSnapshot TypedParameters
    {
        get => innerQuery.TypedParameters.Capture();
        set => innerQuery.TypedParameters.ReplaceWith(value);
    }

    public IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions => innerQuery.ParameterDefinitions;

    public IReadOnlyList<ScriptParameterContract> ParameterContracts => innerQuery.ParameterContracts;

    public event QueryPhaseEventHandler PhaseChanged
    {
        add => innerQuery.PhaseChanged += value;
        remove => innerQuery.PhaseChanged -= value;
    }

    public event DataSourceEventHandler DataSourceProgress
    {
        add => innerQuery.DataSourceProgress += value;
        remove => innerQuery.DataSourceProgress -= value;
    }

    public ResultColumns ResultColumns { get; } =
        new(new Column("LineNumber", typeof(int), 0), new Column("Text", typeof(string), 1));

    public void Dispose() => innerQuery.Dispose();

    public IEnumerable<IReadOnlyRow> Stream(QueryRunContext context) =>
        ReadLines(
            context.CancellationToken,
            new TypedQueryRunOptions(
                context.CancellationToken,
                context.TypedParameters,
                context.PhaseChanged,
                context.DataSourceProgress,
                context.QueryProgress,
                context.QueryProgressOptions
            )
            {
                DataSourceWarnings = context.DataSourceWarnings,
            }
        );

    private IEnumerable<Row> ReadLines(CancellationToken token, TypedQueryRunOptions? options)
    {
        var text = kind switch
        {
            DiagnosticSqlCommandKind.Profile => innerQuery
                .RunWithProfile(token, true, options?.QueryProgressOptions, options: options)
                .Drain()
                .ProfileText,
            DiagnosticSqlCommandKind.ExplainAnalyze => CreateExplainAnalyzeText(token, options),
            _ => throw new NotSupportedException($"Diagnostic command kind {kind} is not supported."),
        };

        using var reader = new System.IO.StringReader(text.TrimEnd('\r', '\n'));
        var lineNumber = 0;
        while (reader.ReadLine() is { } line)
        {
            token.ThrowIfCancellationRequested();
            yield return new DiagnosticTextRow(++lineNumber, line);
        }
    }

    private string CreateExplainAnalyzeText(CancellationToken token, TypedQueryRunOptions? options)
    {
        if (operatorCatalog == null)
            throw new InvalidOperationException("EXPLAIN ANALYZE requires an execution plan.");

        var profileResult = innerQuery
            .RunWithProfile(token, false, options?.QueryProgressOptions, options: options)
            .Drain();
        var operators = ExecutionPlanOperatorIdAnnotator.CreateOperatorSnapshots(
            operatorCatalog,
            profileResult.Profile
        );
        var profile = profileResult.Profile with { Operators = operators };
        QueryProfileTelemetry.Emit(profile);

        return ExplainAnalyzeTextPrinter.Print(operatorCatalog.AnnotatedExecutionPlanText, profile);
    }

    private sealed class DiagnosticTextRow(int lineNumber, string text) : Row
    {
        public override int Count => 2;

        public override void VisitColumns<TVisitor>(ref TVisitor visitor) => TypedColumnVisit.All(this, ref visitor);

        public override void VisitColumn<TVisitor>(int columnIndex, ref TVisitor visitor)
        {
            switch (columnIndex)
            {
                case 0:
                    TypedColumnVisit.Apply(columnIndex, lineNumber, ref visitor);
                    return;
                case 1:
                    TypedColumnVisit.Apply(columnIndex, text, ref visitor);
                    return;
                default:
                    throw new ArgumentOutOfRangeException(nameof(columnIndex));
            }
        }
    }
}
