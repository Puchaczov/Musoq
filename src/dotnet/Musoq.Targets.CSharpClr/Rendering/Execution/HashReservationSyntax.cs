using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Musoq.Targets.CSharpClr;

internal static class HashReservationSyntax
{
    internal static StatementSyntax BeginChunk(ExecutionHashReservation reservation)
    {
        var hash = reservation.Hash.Name;
        return SyntaxFactory.ParseStatement($"var {hash}InitialKeys = {hash}.Count;");
    }

    internal static StatementSyntax Reserve(ExecutionHashReservation reservation, string index)
    {
        var (sample, minimum, maximum) = reservation.Sizing;
        var hash = reservation.Hash.Name;
        var count = ChunkedLoopSyntaxFactory.IndexCountName(index);
        // Use the loop's cached row count. Never enumerate ahead or ask a
        // provider for a second count.
        return SyntaxFactory.ParseStatement(
            $$"""
            if ({{index}} == {{sample}} && {{count}} >= {{minimum}} && {{hash}}InitialKeys <= {{count}}
                && {{hash}}InitialKeys < {{maximum}} && {{hash}}.Count - {{hash}}InitialKeys == {{sample}})
            {
                {{hash}}.EnsureCapacity((int)System.Math.Min({{maximum}}L, (long){{count}} + {{hash}}InitialKeys));
            }
            """
        );
    }
}
