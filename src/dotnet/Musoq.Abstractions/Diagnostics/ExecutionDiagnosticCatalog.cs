using System.Collections.Frozen;
using System.Collections.Generic;

namespace Musoq.Abstractions.Diagnostics;

/// <summary>
///     Catalog of error messages for execution and datasource diagnostics.
///     Provides localized and formatted error messages.
/// </summary>
public static class ExecutionDiagnosticCatalog
{
    private static readonly FrozenDictionary<DiagnosticCode, string> MessageTemplates = new Dictionary<
        DiagnosticCode,
        string
    >()
    {
        [DiagnosticCode.MQ7003_RequiredScriptParameterMissing] = "Required script parameter '{0}' was not provided",
        [DiagnosticCode.MQ7004_ScriptParameterTypeMismatch] =
            "Script parameter '{0}' has an incompatible type: expected '{1}', received '{2}'",
        [DiagnosticCode.MQ7005_ScriptParameterNullNotAllowed] = "Script parameter '{0}' cannot be null",
        [DiagnosticCode.MQ7006_UnknownScriptParameter] = "Script parameter '{0}' was provided but is not declared",
        [DiagnosticCode.MQ7007_RecursiveCteIterationLimitExceeded] =
            "Recursive CTE iteration limit of {0} was exceeded.",
        [DiagnosticCode.MQ7008_RecursiveCteRowLimitExceeded] = "Recursive CTE row limit of {0} was exceeded.",
        [DiagnosticCode.MQ7009_RecursiveCteSnapshotLimitExceeded] =
            "Recursive CTE invariant snapshot row limit of {0} was exceeded.",
        [DiagnosticCode.MQ7010_DataSourceOpenFailed] =
            "The data source could not be opened for schema '{0}', source '{1}', alias '{2}'.",
        [DiagnosticCode.MQ7011_DataSourceReadFailed] =
            "The data source failed while reading rows for schema '{0}', source '{1}', alias '{2}'.",
        [DiagnosticCode.MQ7012_DataSourceCleanupFailed] =
            "The data source failed while cleaning up rows for schema '{0}', source '{1}', alias '{2}'.",
        [DiagnosticCode.MQ7013_StructuralInputLimitExceeded] =
            "Structural input exceeded its {0} limit of {1} (observed {2}) at '{3}'.",
        [DiagnosticCode.MQ7016_ScalarSubqueryCardinalityViolation] = "Scalar subquery returned more than one row.",
        [DiagnosticCode.MQ7015_InvalidRuntimeRegex] = "The runtime RLIKE pattern is invalid.",
        [DiagnosticCode.MQ7017_RegexMatchTimeout] = "The pattern predicate exceeded its regex match timeout.",
        [DiagnosticCode.MQ7019_InvalidRuntimePagingCount] =
            "Paging count must be an integral value between 0 and 2147483647; null is not allowed.",
        [DiagnosticCode.MQ7018_NumericOverflow] =
            "Numeric execution exceeded the range of its result or accumulator type.",
        [DiagnosticCode.MQ7021_ReversedInterval] = "Interval start exceeds its end.",
        [DiagnosticCode.MQ7020_ReportedDataSourceFailure] = "The datasource reported a failure.",
        [DiagnosticCode.MQ5027_ReportedDataSourceWarning] = "The datasource reported a warning.",
        [DiagnosticCode.MQ7014_MalformedRuntimeInput] = "Runtime input is malformed.",
        [DiagnosticCode.MQ7101_InterpretationInsufficientData] = "Input ended before interpretation could finish.",
        [DiagnosticCode.MQ7102_InterpretationValidationFailed] =
            "Input did not satisfy an interpretation validation rule.",
        [DiagnosticCode.MQ7103_InterpretationPatternMismatch] = "Input did not match the expected pattern.",
        [DiagnosticCode.MQ7104_InterpretationLiteralMismatch] = "Input did not contain the expected literal.",
        [DiagnosticCode.MQ7105_InterpretationDelimiterNotFound] = "The expected delimiter was not found in the input.",
        [DiagnosticCode.MQ7106_InterpretationExpectedDelimiter] = "The expected opening delimiter was not found.",
        [DiagnosticCode.MQ7107_InterpretationInvalidSize] = "The interpretation produced an invalid size.",
        [DiagnosticCode.MQ7108_InterpretationInvalidPosition] =
            "The interpretation produced an invalid input position.",
        [DiagnosticCode.MQ7109_InterpretationMaxIterationsExceeded] =
            "The interpretation exceeded its maximum iteration count.",
        [DiagnosticCode.MQ7110_InterpretationEncodingError] = "Input could not be decoded using the expected encoding.",
        [DiagnosticCode.MQ7111_InterpretationExpectedWhitespace] = "Expected whitespace was not found in the input.",
        [DiagnosticCode.MQ7112_InterpretationNoAlternativeMatched] =
            "Input did not match any available interpretation alternative.",
        [DiagnosticCode.MQ7113_InterpretationInvalidSchemaReference] =
            "The interpretation references a missing or circular schema.",
        [DiagnosticCode.MQ7114_InterpretationFieldReferenceError] =
            "The interpretation could not resolve a field reference.",
        [DiagnosticCode.MQ7115_InterpretationGeneralError] = "Input could not be interpreted.",
        [DiagnosticCode.MQ9001_InternalCompilerError] =
            "The compiler encountered an internal failure. Reference '{0}' when reporting this issue.",
        [DiagnosticCode.MQ9002_InternalExecutionError] =
            "The query encountered an internal execution failure. Reference '{0}' when reporting this issue.",
    }.ToFrozenDictionary();

    /// <summary>
    ///     Checks whether a diagnostic has a shared message template.
    /// </summary>
    internal static bool HasTemplate(DiagnosticCode code)
    {
        return MessageTemplates.ContainsKey(code);
    }

    internal static string GetTemplate(DiagnosticCode code)
    {
        return MessageTemplates.TryGetValue(code, out var template) ? template : $"Error {code}";
    }

    /// <summary>
    ///     Gets a formatted message for a diagnostic code.
    /// </summary>
    public static string GetMessage(DiagnosticCode code, params object[] args)
    {
        ArgumentNullException.ThrowIfNull(args);
        var template = GetTemplate(code);

        try
        {
            return args.Length > 0
                ? string.Format(System.Globalization.CultureInfo.InvariantCulture, template, args)
                : template;
        }
        catch (FormatException)
        {
            return template;
        }
    }

    /// <summary>
    ///     Gets the default severity for a diagnostic code.
    /// </summary>
    public static DiagnosticSeverity GetDefaultSeverity(DiagnosticCode code)
    {
        var codeValue = (int)code;

        return codeValue switch
        {
            (int)DiagnosticCode.MQ8003_GeneratedSourceWarning => DiagnosticSeverity.Warning,
            (int)DiagnosticCode.MQ5101_QueryIntentHint => DiagnosticSeverity.Hint,
            >= 5000 and < 6000 => DiagnosticSeverity.Warning,
            >= 1000 and < 5000 => DiagnosticSeverity.Error,
            >= 6000 and < 9000 => DiagnosticSeverity.Error,
            _ => DiagnosticSeverity.Error,
        };
    }

    /// <summary>
    ///     Generates a "did you mean?" suggestion using Levenshtein distance.
    /// </summary>
    public static string? GetDidYouMeanSuggestion(string input, IEnumerable<string> candidates, int maxDistance = 3)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(candidates);

        string? bestMatch = null;
        var bestDistance = int.MaxValue;
        foreach (var candidate in candidates)
        {
            var distance = ComputeLevenshteinDistance(input.ToUpperInvariant(), candidate.ToUpperInvariant());
            if (distance < bestDistance && distance <= maxDistance)
            {
                bestDistance = distance;
                bestMatch = candidate;
            }
        }

        return bestMatch;
    }

    /// <summary>
    ///     Gets the closest spelling candidates at the same minimum edit distance.
    ///     Candidate values are preserved exactly and ambiguous ties are retained
    ///     so callers can avoid presenting an arbitrary automatic fix.
    /// </summary>
    public static IReadOnlyList<string> GetDidYouMeanCandidates(
        string input,
        IEnumerable<string> candidates,
        int maxDistance = 3,
        int maxCandidates = 5
    )
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(candidates);

        if (maxDistance < 0 || maxCandidates <= 0)
            return [];

        var canonicalCandidates = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var candidate in candidates)
        {
            if (string.IsNullOrWhiteSpace(candidate))
                continue;

            if (
                !canonicalCandidates.TryGetValue(candidate, out var existing)
                || string.CompareOrdinal(candidate, existing) < 0
            )
                canonicalCandidates[candidate] = candidate;
        }

        var orderedCandidates = new List<string>(canonicalCandidates.Values);
        orderedCandidates.Sort(StringComparer.Ordinal);

        var normalizedInput = input.ToUpperInvariant();
        var bestDistance = int.MaxValue;
        var bestCandidates = new List<string>();
        foreach (var candidate in orderedCandidates)
        {
            var distance = ComputeLevenshteinDistance(normalizedInput, candidate.ToUpperInvariant());
            if (distance > maxDistance)
                continue;

            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestCandidates.Clear();
            }

            if (distance == bestDistance)
                bestCandidates.Add(candidate);
        }

        if (bestCandidates.Count > maxCandidates)
            bestCandidates.RemoveRange(maxCandidates, bestCandidates.Count - maxCandidates);

        return bestCandidates;
    }

    private static int ComputeLevenshteinDistance(string source, string candidate)
    {
        var sourceLength = source.Length;
        var candidateLength = candidate.Length;
        var distances = new int[sourceLength + 1][];

        if (sourceLength == 0)
            return candidateLength;
        if (candidateLength == 0)
            return sourceLength;

        for (var i = 0; i <= sourceLength; i++)
            distances[i] = new int[candidateLength + 1];

        for (var i = 0; i <= sourceLength; i++)
            distances[i][0] = i;
        for (var j = 0; j <= candidateLength; j++)
            distances[0][j] = j;

        for (var i = 1; i <= sourceLength; i++)
        for (var j = 1; j <= candidateLength; j++)
        {
            var cost = source[i - 1] == candidate[j - 1] ? 0 : 1;
            distances[i][j] = Math.Min(
                Math.Min(distances[i - 1][j] + 1, distances[i][j - 1] + 1),
                distances[i - 1][j - 1] + cost
            );
        }

        return distances[sourceLength][candidateLength];
    }
}
