using System.Collections.Generic;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Musoq.Targets.CSharpClr;

public sealed partial class ExecutionCSharpRenderer
{
    private BlockSyntax CreateStoredReductions(
        string rows,
        string index,
        string length,
        StoredNumericAggregates aggregates,
        ExecutionRenderContext context
    )
    {
        var body = SyntaxFactory.Block(RenderEnsureAggregateGroup(aggregates.GlobalGroup!, context));
        var validity = new HashSet<int>();
        for (int n = 0; n < aggregates.Reductions.Count; n++)
        {
            var reduction = aggregates.Reductions[n];
            var state = CreateAggregateAccumulatorAccess(reduction.Set.Group, reduction.Set.Accumulator);
            var call = $"{rows}.{StoredAggregateReductionSyntax.MethodName(n)}({index}, {length})";
            if (reduction.IsSum)
            {
                var average = reduction.Kind == AggregateInlineKind.Avg;
                var sum = average ? $"{state}.Sum" : $"{state}.Value";
                var method = StoredAggregateReductionSyntax.MethodName(n);
                body = body.AddStatements(
                    SyntaxFactory.ParseStatement(
                        $"{sum} = {rows}.{method}({index}, {length}, {sum}, {state}.HasValue);"
                    )
                );
                if (average)
                    body = body.AddStatements(
                        SyntaxFactory.ParseStatement($"{state}.Count = checked({state}.Count + {length});")
                    );
                body = body.AddStatements(SyntaxFactory.ParseStatement($"{state}.HasValue = true;"));
                continue;
            }

            var mask = reduction.Filter == null ? null : call;
            if (reduction.NeedsValidity)
            {
                var column = reduction.Input!.Index;
                var method = StoredAggregateReductionSyntax.ValidityName(column);
                var valid = index + method;
                if (validity.Add(column))
                    body = body.AddStatements(
                        SyntaxFactory.ParseStatement($"ulong {valid} = {rows}.{method}({index}, {length});")
                    );
                mask = mask == null ? valid : $"{valid} & {mask}";
            }
            if (reduction.IsCount)
            {
                var count = mask == null ? length : $"System.Numerics.BitOperations.PopCount({mask})";
                body = body.AddStatements(
                    SyntaxFactory.ParseStatement($"{state}.Count = checked({state}.Count + (long){count});")
                );
            }
            else
            {
                var op = reduction.Kind == AggregateInlineKind.Min ? "Min" : "Max";
                var value = index + StoredAggregateReductionSyntax.MethodName(n);
                if (reduction.UsesMaskedExtremum)
                {
                    var column = ColumnarStoredTableSyntaxFactory.CreateColumnName(reduction.Input!.Index);
                    var unwrap = reduction.NeedsValidity ? ".GetValueOrDefault()" : string.Empty;
                    body = body.AddStatements(
                        SyntaxFactory.ParseStatement(
                            $$"""
                            {
                                ulong {{value}}Remaining = {{mask}};
                                while ({{value}}Remaining != 0)
                                {
                                    var {{value}} = {{rows}}.{{column}}[{{index}} + System.Numerics.BitOperations.TrailingZeroCount({{value}}Remaining)]{{unwrap}};
                                    {{value}}Remaining &= {{value}}Remaining - 1;
                                    {{state}}.Value = {{state}}.HasValue ? Math.{{op}}({{state}}.Value, {{value}}) : {{value}};
                                    {{state}}.HasValue = true;
                                }
                            }
                            """
                        )
                    );
                    continue;
                }
                body = body.AddStatements(
                    SyntaxFactory.ParseStatement(
                        $"{{ var {value} = {call}; {state}.Value = {state}.HasValue ? Math.{op}({state}.Value,{value}) : {value}; {state}.HasValue = true; }}"
                    )
                );
            }
        }
        return body;
    }
}
