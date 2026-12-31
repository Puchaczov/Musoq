using System.Collections.Generic;

namespace Musoq.Targets.CSharpClr;

public sealed partial class ExecutionCSharpRenderer
{
    // The ordered stream contains only present values of one stable input. All numeric
    // states therefore have the same first value and can stay in locals for a whole page.
    private static string RenderOrderedDoubleFold(SharedNumericUpdates shared)
    {
        var total = shared.Total!;
        var source = CreateAggregateAccumulatorAccess(total.Group, total.Accumulator);
        var start = new List<string>();
        var update = new List<string>();
        var finish = new List<string>();
        foreach (var set in shared.Sets)
        {
            var state = CreateAggregateAccumulatorAccess(set.Group, set.Accumulator);
            var kind = AggregateInlinePolicy.Resolve(set.Accumulator.Kernel);
            if (kind is AggregateInlineKind.Avg or AggregateInlineKind.CountNullable)
                finish.Add($"{state}.Count = checked({state}.Count + __values.Length);");

            switch (kind)
            {
                case AggregateInlineKind.CountNullable:
                    continue;
                case AggregateInlineKind.Sum:
                case AggregateInlineKind.Avg:
                    finish.Add($"{state}.{TotalField(set)} = __sum;");
                    break;
                case AggregateInlineKind.Min:
                case AggregateInlineKind.Max:
                    var local = $"__extreme{start.Count}";
                    var comparison = kind == AggregateInlineKind.Min ? "<" : ">";
                    start.Add($"var {local} = __hasValue ? {state}.Value : __values[0];");
                    update.Add($"if (__value {comparison} {local}) {local} = __value;");
                    finish.Add($"{state}.Value = {local};");
                    break;
                default:
                    throw new InvalidOperationException("Unsupported ordered double update.");
            }
            finish.Add($"{state}.HasValue = true;");
        }

        // Seed an empty group with the first reading, including negative zero or NaN.
        // Never add a page subtotal to the previous sum: each addition is observable.
        return $$"""
            if (__values.IsEmpty)
                return;
            var __hasValue = {{source}}.HasValue;
            var __sum = __hasValue ? {{source}}.{{TotalField(total)}} : __values[0];
            {{string.Join("\n", start)}}
            foreach (var __value in __values[(__hasValue ? 0 : 1)..])
            {
                __sum += __value;
                {{string.Join("\n", update)}}
            }
            {{string.Join("\n", finish)}}
            """;
    }
}
