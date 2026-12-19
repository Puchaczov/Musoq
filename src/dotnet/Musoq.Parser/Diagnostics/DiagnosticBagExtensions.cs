namespace Musoq.Parser.Diagnostics;

public static class DiagnosticBagExtensions
{
    /// <summary>
    ///     Converts an exception to a diagnostic and records it as an error in the bag.
    /// </summary>
    /// <param name="bag">The diagnostic bag to add to.</param>
    /// <param name="exception">The exception to convert and record.</param>
    /// <param name="sourceText">Optional source text for line/column information.</param>
    /// <returns>True if the error was added; otherwise false.</returns>
    public static bool AddError(this DiagnosticBag bag, Exception exception, SourceText? sourceText)
    {
        var diagnostic = exception.ToDiagnosticOrGeneric(sourceText);
        return bag.Add(diagnostic);
    }
}
