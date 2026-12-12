using Musoq.Parser;
using Musoq.Parser.Diagnostics;

namespace Musoq.Evaluator.Exceptions;

public sealed class ReversedIntervalException : InvalidOperationException, IDiagnosticException
{
    public ReversedIntervalException(string side)
        : this(side, 0, null, null) { }

    internal ReversedIntervalException(string side, long location, object? start, object? end)
        : base(
            side switch
            {
                "first" => "The first interval starts after its end. Check endpoint order and units.",
                "second" => "The second interval starts after its end. Check endpoint order and units.",
                _ => $"The {side} interval starts after its end. Check endpoint order and units.",
            }
        )
    {
        Side = side;
        if (location != 0)
            Span = new TextSpan((int)(location >> 32), (int)location);
        Start = Format(start);
        End = Format(end);
    }

    private static string? Format(object? value) =>
        value switch
        {
            DateTime date => date.ToString("O", System.Globalization.CultureInfo.InvariantCulture),
            DateTimeOffset offset => offset.ToString("O", System.Globalization.CultureInfo.InvariantCulture),
            int or long or decimal or TimeSpan => Convert.ToString(
                value,
                System.Globalization.CultureInfo.InvariantCulture
            ),
            _ => null,
        };

    public string Side { get; }
    public string? Start { get; }
    public string? End { get; }
    public DiagnosticCode Code => DiagnosticCode.MQ7021_ReversedInterval;
    public TextSpan? Span { get; }

    private static readonly DiagnosticAction Repair = DiagnosticAction.Suggestion(
        "Check source values or guard reversed rows before evaluating the interval."
    );

    public Diagnostic ToDiagnostic(SourceText? sourceText = null)
    {
        SourceLocation Location(int position) =>
            sourceText?.GetLocation(position) ?? new SourceLocation(position, 1, position + 1);

        return new Diagnostic(
            Code,
            DiagnosticSeverity.Error,
            Message,
            Span is { } start ? Location(start.Start) : SourceLocation.None,
            Span is { } end ? Location(end.End) : SourceLocation.None,
            suggestedFixes: [Repair],
            sourceKind: DiagnosticSourceKind.Runtime,
            arguments: Start is not null && End is not null
                ? [new("side", Side), new("start", Start), new("end", End)]
                : [new("side", Side)]
        );
    }
}
