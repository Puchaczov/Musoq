using System.Linq;

namespace Musoq.Evaluator.IR.Execution;

public static partial class ExecutionPlanPrinter
{
    private static string FormatRangeIndexKey(ExecutionCreateRangeIndex createIndex)
    {
        return string.Join(
            ", ",
            (createIndex.PartitionKeys ?? [])
                .Select(key => FormatExpression(key.Right))
                .Append(
                    $"{FormatExpression(createIndex.CandidateKey)} {FormatBinaryOperator(createIndex.ComparisonKind)}"
                )
                .Concat(
                    createIndex.SecondaryKey is { } second
                        ? new[]
                        {
                            $"{FormatExpression(second)} {FormatBinaryOperator(createIndex.SecondaryComparison)}",
                        }
                        : []
                )
        );
    }

    private static string FormatRangeProbeKey(ExecutionRangeProbe rangeProbe)
    {
        return string.Join(
            " and ",
            (rangeProbe.PartitionKeys ?? [])
                .Select(key => $"{FormatExpression(key.Left)} = {FormatExpression(key.Right)}")
                .Append(
                    rangeProbe.SecondaryKey is { } second
                        ? $"({FormatExpression(rangeProbe.ProbeKey)}, {FormatExpression(second)})"
                        : FormatExpression(rangeProbe.ProbeKey)
                )
        );
    }
}
