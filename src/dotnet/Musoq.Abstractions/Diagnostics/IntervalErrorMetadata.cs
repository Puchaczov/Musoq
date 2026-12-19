using System.Collections.Generic;
using static Musoq.Abstractions.Diagnostics.ErrorMetadataCatalog;

namespace Musoq.Abstractions.Diagnostics;

internal static class IntervalErrorMetadataCatalog
{
    public static IEnumerable<ErrorMetadata> Build()
    {
        foreach (var code in new[] { DiagnosticCode.MQ3123_ReversedInterval, DiagnosticCode.MQ7021_ReversedInterval })
            yield return Entry(
                code,
                "An interval start cannot exceed its end.",
                ["Check endpoint order and units.", "Use an explicit guard to exclude malformed input rows."],
                "Core Spec - Interval predicates"
            );
        yield return Entry(
            DiagnosticCode.MQ2049_InvalidIntervalPredicate,
            "OVERLAPS requires two pairs of endpoints.",
            ["Use (start1, end1) OVERLAPS (start2, end2).", "Combine separate comparisons with AND or OR."],
            "Core Spec - Interval predicates"
        );
    }
}
