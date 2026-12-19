using System.Collections.Generic;
using static Musoq.Abstractions.Diagnostics.ErrorMetadataCatalog;

namespace Musoq.Abstractions.Diagnostics;

internal static partial class SemanticErrorMetadataCatalog
{
    private static IEnumerable<ErrorMetadata> BuildAsOfJoinMetadata() =>
        [
            AsOfEntry(
                DiagnosticCode.MQ3036_AsOfJoinMissingInequality,
                "An ASOF JOIN requires exactly one inequality condition to identify the nearest match.",
                [
                    "Add one inequality predicate between the left and right sources.",
                    "Keep equality predicates for partitioning and one inequality for the as-of ordering.",
                ]
            ),
            AsOfEntry(
                DiagnosticCode.MQ3037_AsOfJoinMultipleInequalities,
                "An ASOF JOIN contains more than one inequality condition.",
                [
                    "Keep only the inequality that defines the as-of ordering.",
                    "Move additional range checks to WHERE when they are row filters.",
                ]
            ),
            AsOfEntry(
                DiagnosticCode.MQ3038_AsOfJoinOrNotSupported,
                "The ASOF JOIN ON clause does not support OR conditions.",
                [
                    "Rewrite the join condition using AND predicates.",
                    "Split OR alternatives into separate queries when needed.",
                ]
            ),
            AsOfEntry(
                DiagnosticCode.MQ3039_AsOfJoinInequalityMustReferenceBothSides,
                "The ASOF JOIN inequality must compare values from the left and right sources.",
                [
                    "Reference one column from each side of the join in the inequality.",
                    "Use source aliases to make each side explicit.",
                ]
            ),
            AsOfEntry(
                DiagnosticCode.MQ3040_AsOfJoinInequalityColumnNotOrderable,
                "The ASOF JOIN inequality uses a column type that cannot be ordered.",
                [
                    "Use a numeric, date, or other comparable column for the as-of inequality.",
                    "Convert the column to an orderable type before joining.",
                ]
            ),
            AsOfEntry(
                DiagnosticCode.MQ3119_AsOfJoinTieBreakRequiresRightSide,
                "ASOF JOIN TIE BREAK BY orders right-side candidates within one match key.",
                ["Reference only right-side columns in TIE BREAK BY."]
            ),
            AsOfEntry(
                DiagnosticCode.MQ3120_AsOfJoinTieBreakNotOrderable,
                "ASOF JOIN TIE BREAK BY requires an orderable expression.",
                ["Choose an orderable right-side expression for TIE BREAK BY."]
            ),
            AsOfEntry(
                DiagnosticCode.MQ3121_AsOfJoinUnsupportedOnCondition,
                "ASOF JOIN ON builds equality partitions and selects the nearest match using one ordered comparison.",
                ["Use equality (=) for partition conditions and one ordered comparison (>=, >, <=, <)."]
            ),
            AsOfEntry(
                DiagnosticCode.MQ3122_AsOfJoinComparisonRequiresOppositeSides,
                "ASOF JOIN ON compares one left-side expression with one right-side expression in each condition.",
                ["Qualify each operand with its source alias and keep each operand on one side of the join."]
            ),
        ];

    private static ErrorMetadata AsOfEntry(DiagnosticCode code, string explanation, string[] suggestedFixes) =>
        Entry(code, explanation, suggestedFixes, "Core Spec - ASOF JOIN");
}
