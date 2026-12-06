using Musoq.Parser;
using Musoq.Parser.Nodes.From;

namespace Musoq.Evaluator.Utils;

internal static class SourceInvocationSpanExtensions
{
    public static TextSpan? GetInvocationSpan(this SchemaFromNode source)
    {
        return (source.SchemaSpan ?? source.MethodSpan) is { IsEmpty: false } start
            ? start.Through(source.MethodSpan ?? TextSpan.Empty).Through(source.Parameters.Span)
            : null;
    }
}
