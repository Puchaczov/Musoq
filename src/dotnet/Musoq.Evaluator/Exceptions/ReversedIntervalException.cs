using Musoq.Parser;
using Musoq.Parser.Diagnostics;

namespace Musoq.Evaluator.Exceptions;

public sealed class ReversedIntervalException(string side)
    : InvalidOperationException($"The {side} interval starts after its end. Check endpoint order and units."),
        IDiagnosticException
{
    public DiagnosticCode Code => DiagnosticCode.MQ7021_ReversedInterval;
    public TextSpan? Span => null;

    public Diagnostic ToDiagnostic(SourceText? sourceText = null) =>
        Diagnostic.ErrorUnknownLocation(Code, Message, sourceKind: DiagnosticSourceKind.Runtime);
}
