using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Musoq.Evaluator.Helpers;

namespace Musoq.Targets.CSharpClr;

internal sealed record WindowPartitionPositionSyntax(string Indices, string Start, string Count);

internal static class LibraryWindowBatchSyntax
{
    internal static bool HasLibraryWindowBatch(ExecutionWindowAggregateKernel kernel) =>
        kernel.Descriptor.LibraryBatch is not null;

    public static StatementSyntax CreatePartition(
        ExecutionWindowAggregateKernel kernel,
        WindowPartitionPositionSyntax partition,
        StatementSyntax serialFallback
    )
    {
        var operation = kernel.Descriptor.LibraryBatch!.RequireClrMethod();
        var contextType = Musoq.Runtime.RuntimeTypeNames.GetCastableType(
            operation.GetParameters()[0].ParameterType.GetElementType()!
        );
        var batchType = Musoq.Runtime.RuntimeTypeNames.GetCastableType(operation.DeclaringType!);
        var context = $"{kernel.Results.Name}BatchContext";
        var indices = $"new System.ReadOnlySpan<int>({partition.Indices}, {partition.Start}, {partition.Count})";
        var setup = string.Empty;
        string initializer;
        if (kernel.BatchRowOffsets is { } offsets)
        {
            initializer =
                $"{contextType}.ForRows({kernel.CapturedValuesName}, {indices}, {Literal(offsets.Start)}, {Literal(offsets.End)}, {kernel.Results.Name}, token)";
        }
        else
        {
            if (!kernel.PeerBatchThreshold.HasValue)
                setup = ResolveBoundaries(kernel, partition);
            initializer =
                $"new {contextType}({kernel.CapturedValuesName}, {indices}, {kernel.Results.Name}BatchStarts, {kernel.Results.Name}BatchEnds, {kernel.Results.Name}, token)";
        }

        if (kernel.PeerBatchThreshold is { } threshold)
            return PeerWindowBatchSyntax.Create(
                kernel,
                partition,
                threshold,
                $"var {context} = {initializer};",
                $"{batchType}.{operation.Name}(in {context})",
                serialFallback
            );

        return SyntaxFactory.ParseStatement(
            $$"""
            {
                {{setup}}
                var {{context}} = {{initializer}};
                if (!{{batchType}}.{{operation.Name}}(in {{context}}))
                {
                    {{serialFallback.NormalizeWhitespace().ToFullString()}}
                }
            }
            """
        );
    }

    private static string Literal(int? offset) => offset?.ToString(CultureInfo.InvariantCulture) ?? "null";

    private static string ResolveBoundaries(
        ExecutionWindowAggregateKernel kernel,
        WindowPartitionPositionSyntax partition
    )
    {
        var prefix = kernel.Results.Name;
        var position = $"{prefix}BatchPosition";
        var starts = $"{prefix}BatchStarts";
        var ends = $"{prefix}BatchEnds";
        var frameStart = WindowRangeFrameSyntax
            .CreateAggregateFrameExpression(kernel, true, partition, position)
            .NormalizeWhitespace()
            .ToFullString();
        var frameEnd = WindowRangeFrameSyntax
            .CreateAggregateFrameExpression(kernel, false, partition, position)
            .NormalizeWhitespace()
            .ToFullString();
        return $$"""
            var {{starts}} = new int[{{partition.Count}}];
            var {{ends}} = new int[{{partition.Count}}];
            for (int {{position}} = 0; {{position}} < {{partition.Count}}; ++{{position}})
            {
                if (({{position}} & 1023) == 0)
                    token.ThrowIfCancellationRequested();
                {{starts}}[{{position}}] = {{frameStart}};
                {{ends}}[{{position}}] = {{frameEnd}};
            }
            """;
    }
}
