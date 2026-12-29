using System.Collections.Generic;
using System.Globalization;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Musoq.Targets.CSharpClr;

internal static class StoredAggregateReductionSyntax
{
    internal static string MethodName(int index) => "Reduce" + index.ToString(CultureInfo.InvariantCulture);

    internal static string ValidityName(int index) => "Validity" + index.ToString(CultureInfo.InvariantCulture);

    internal static IEnumerable<MemberDeclarationSyntax> CreateMembers(StoredNumericAggregates aggregates)
    {
        var validity = new HashSet<int>();
        for (int index = 0; index < aggregates.Reductions.Count; index++)
        {
            var reduction = aggregates.Reductions[index];
            if (reduction.Filter is { } filter)
                yield return StoredNumericMaskSyntax.Create(filter, MethodName(index));
            if (reduction.Input is not { } column)
                continue;
            if (reduction.NeedsValidity && validity.Add(column.Index))
                yield return CreateValidity(column);
            if (reduction.IsSum)
                yield return StoredSumSyntax.Create(MethodName(index), column, reduction.IsCheckedSum);
            else if (!reduction.IsCount && !reduction.UsesMaskedExtremum)
                yield return CreateExtremum(MethodName(index), column, reduction.Kind);
        }
    }

    private static MemberDeclarationSyntax CreateValidity(NumericColumn column)
    {
        var field = ColumnarStoredTableSyntaxFactory.CreateColumnName(column.Index);
        var name = ValidityName(column.Index);
        if (StoredNumericConsumer.UsesValidityBitmap(column.Type))
            return SyntaxFactory.ParseMemberDeclaration(
                $"public ulong {name}(int start, int length) => {field}.Valid(start) & (ulong.MaxValue >> (64 - length));"
            )!;
        return SyntaxFactory.ParseMemberDeclaration(
            $$"""
            public ulong {{name}}(int start, int length)
            {
                var values = {{field}}.GetSpan(start, length);
                ulong valid = 0;
                for (int i = 0; i < length; i++)
                    valid |= (values[i].HasValue ? 1UL : 0UL) << i;
                return valid;
            }
            """
        )!;
    }

    private static MemberDeclarationSyntax CreateExtremum(string name, NumericColumn column, AggregateInlineKind kind)
    {
        var type = CreateTypeSyntax(column.Type.RequireClrType());
        var field = ColumnarStoredTableSyntaxFactory.CreateColumnName(column.Index);
        var op = kind == AggregateInlineKind.Min ? "Min" : "Max";
        const string vector = "System.Runtime.Intrinsics.Vector256";
        // Calls have at least one populated element. Seed with an input to preserve both integer extremes.
        return SyntaxFactory.ParseMemberDeclaration(
            $$"""
            public {{type}} {{name}}(int start, int length)
            {
                var values = {{field}}.GetSpan(start, length);
                var result = values[0];
                int i = 0;
                int width = {{vector}}<{{type}}>.Count;
                if ({{vector}}.IsHardwareAccelerated && length >= width)
                {
                    var lanes = {{vector}}.Create<{{type}}>(values.Slice(0, width));
                    for (i = width; i <= length - width; i += width)
                        lanes = {{vector}}.{{op}}(lanes, {{vector}}.Create<{{type}}>(values.Slice(i, width)));
                    for (int lane = 0; lane < width; lane++)
                        result = Math.{{op}}(result, {{vector}}.GetElement(lanes, lane));
                }
                for (; i < length; i++)
                    result = Math.{{op}}(result, values[i]);
                return result;
            }
            """
        )!;
    }
}
