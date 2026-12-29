using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Musoq.Targets.CSharpClr;

internal static class StoredSumSyntax
{
    internal static MemberDeclarationSyntax Create(string name, NumericColumn input, bool checkedSum)
    {
        var type = CreateTypeSyntax(input.Type.RequireClrType());
        var field = ColumnarStoredTableSyntaxFactory.CreateColumnName(input.Index);
        const string vector = "System.Runtime.Intrinsics.Vector256";
        // Bound each term by the remaining headroom divided by the segment size. This proves
        // every ordered prefix, SIMD lane and horizontal addition fits. Replay uncertain segments.
        var fastPath = checkedSum
            ? $$"""
                if ({{vector}}.IsHardwareAccelerated && length == 64 && sum != {{type}}.MinValue)
                {
                    var limit = ({{type}}.MaxValue - Math.Abs(sum)) / 64;
                    var maximum = {{vector}}.Create(limit);
                    var minimum = {{vector}}.Create(-limit);
                    var lanes = {{vector}}<{{type}}>.Zero;
                    int offset = 0;
                    for (; offset < length; offset += width)
                    {
                        var block = {{vector}}.Create<{{type}}>(values.Slice(offset, width));
                        if ({{vector}}.GreaterThanAny(block, maximum) || {{vector}}.LessThanAny(block, minimum))
                            break;
                        lanes += block;
                    }
                    if (offset == length)
                        return checked(sum + {{vector}}.Sum(lanes));
                }
                """
            : $$"""
                if ({{vector}}.IsHardwareAccelerated && length >= width)
                {
                    var lanes = {{vector}}.Create<{{type}}>(values.Slice(0, width));
                    for (i = width; i <= length - width; i += width)
                        lanes += {{vector}}.Create<{{type}}>(values.Slice(i, width));
                    var partial = {{vector}}.Sum(lanes);
                    sum = hasValue ? sum + partial : partial;
                    hasValue = true;
                }
                """;
        return SyntaxFactory.ParseMemberDeclaration(
            $$"""
            public {{type}} {{name}}(int start, int length, {{type}} sum, bool hasValue)
            {
                var values = {{field}}.GetSpan(start, length);
                var width = {{vector}}<{{type}}>.Count;
                int i = 0;
                {{fastPath}}
                if (!hasValue) sum = values[i++];
                for (; i < length; i++)
                    sum = checked(sum + values[i]);
                return sum;
            }
            """
        )!;
    }
}
