using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Musoq.Targets.CSharpClr;

internal static class PeerWindowBatchSyntax
{
    internal static StatementSyntax Create(
        ExecutionWindowAggregateKernel kernel,
        WindowPartitionPositionSyntax partition,
        int threshold,
        string initialize,
        string evaluate,
        StatementSyntax serial
    )
    {
        var (indices, start, count) = partition;
        var prefix = kernel.Results.Name;
        var keys = WindowRangeFrameSyntax.GetAggregateRangeKeysName(kernel);
        var p = prefix + "BatchPosition";
        var row = prefix + "BatchRow";
        var starts = prefix + "BatchStarts";
        var ends = prefix + "BatchEnds";
        var buffer = prefix + "Bounds";
        var pool = "System.Buffers.ArrayPool<int>.Shared";

        string Bound(bool first) =>
            ExecutionCSharpRenderer.FrameBound(kernel, first, row, partition, p).NormalizeWhitespace().ToFullString();

        return SyntaxFactory.ParseStatement(
            $$"""
            {
                int[] {{buffer}} = null;
                bool {{prefix}}Evaluated = false;
                try
                {
                    if ({{count}} >= {{threshold}} && {{count}} <= System.Array.MaxLength / 2
                        && {{keys}}[{{indices}}[{{start}}]] != {{keys}}[{{indices}}[{{start}} + {{count}} - 1]])
                    {
                        {{buffer}} = {{pool}}.Rent({{count}} * 2);
                        var {{starts}} = new System.Span<int>({{buffer}}, 0, {{count}});
                        var {{ends}} = new System.Span<int>({{buffer}}, {{count}}, {{count}});
                        for (int {{p}} = 0; {{p}} < {{count}}; ++{{p}})
                        {
                            if (({{p}} & 1023) == 0)
                                token.ThrowIfCancellationRequested();
                            var {{row}} = {{indices}}[{{start}} + {{p}}];
                            if ({{p}} > 0 && {{keys}}[{{row}}] == {{keys}}[{{indices}}[{{start}} + {{p}} - 1]])
                            {
                                {{starts}}[{{p}}] = {{starts}}[{{p}} - 1];
                                {{ends}}[{{p}}] = {{ends}}[{{p}} - 1];
                                continue;
                            }
                            {{starts}}[{{p}}] = {{Bound(true)}};
                            {{ends}}[{{p}}] = {{Bound(false)}};
                        }
                        {{initialize}}
                        {{prefix}}Evaluated = {{evaluate}};
                    }
                    if (!{{prefix}}Evaluated)
                    {
                        {{serial.NormalizeWhitespace().ToFullString()}}
                    }
                }
                finally
                {
                    if ({{buffer}} != null)
                        {{pool}}.Return({{buffer}});
                }
            }
            """
        );
    }
}
