using System.Collections.Generic;
using Musoq.Parser.Diagnostics;

namespace Musoq.Schema.Diagnostics;

/// <summary>Provides spelling guidance for provider-reported unknown columns.</summary>
public static class DataSourceColumnDiagnostics
{
    /// <summary>
    ///     Returns a display-only hint for a unique, safe spelling match among the source's known columns.
    ///     Returns <see langword="null" /> when there is no suitable correction.
    /// </summary>
    public static string? GetSpellingHint(string unknownColumn, IEnumerable<string> knownColumns)
    {
        var candidates = ExecutionDiagnosticCatalog.GetDidYouMeanCandidates(unknownColumn, knownColumns);
        if (
            candidates is not [var candidate]
            || string.Equals(unknownColumn, candidate, StringComparison.Ordinal)
            || !DiagnosticSafety.IsSafeSuggestedIdentifier(candidate)
        )
            return null;

        return $"Did you mean {DiagnosticSafety.QuoteForDisplay(candidate)}?";
    }
}
