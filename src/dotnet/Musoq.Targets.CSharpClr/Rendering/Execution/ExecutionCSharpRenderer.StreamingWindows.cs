using System.Collections.Generic;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Musoq.Evaluator.Helpers;
using Musoq.Evaluator.IR.Bindings;
using Musoq.Runtime;

namespace Musoq.Targets.CSharpClr;

public sealed partial class ExecutionCSharpRenderer
{
    private static string WindowValueType(ExecutionExpression value)
    {
        var type = value.ReturnType.RequireClrType();
        return RuntimeTypeNames.GetCastableType(Nullable.GetUnderlyingType(type) ?? type);
    }

    private static string WindowAccumulator(ExecutionWindowStep step)
    {
        var name = step.Operation.Kind switch
        {
            StreamingWindowKind.Count => "CountNullableAggregateKernel",
            StreamingWindowKind.Sum => "SumAggregateKernel",
            _ => throw new ArgumentOutOfRangeException(nameof(step)),
        };
        return $"global::Musoq.Plugins.{name}<{WindowValueType(step.Value!)}>";
    }

    private static IEnumerable<StatementSyntax> DeclareWindowState(ExecutionWindowStream windows)
    {
        var prefix = windows.Steps[0].Result.Name;
        yield return SyntaxFactory.ParseStatement($"long {prefix}Position = 0;");
        if (windows.Partition is { } key)
            yield return SyntaxFactory.ParseStatement(
                $"{RuntimeTypeNames.GetCastableType(key.ReturnType.RequireClrType())} {prefix}Partition = default;"
            );

        foreach (var step in windows.Steps)
        {
            var name = step.Result.Name;
            if (step.BufferOwner == name && step.Operation.Lookback is { } lookback)
            {
                var width = (lookback + 1).ToString(CultureInfo.InvariantCulture);
                yield return SyntaxFactory.ParseStatement(
                    $"var {name}Buffer = new {WindowValueType(step.Value!)}?[{width}];"
                );
            }

            if (step.Operation.Kind is StreamingWindowKind.Count or StreamingWindowKind.Sum)
                yield return SyntaxFactory.ParseStatement($"{WindowAccumulator(step)}.State {name}State = default;");
            if (step.Operation is { Kind: StreamingWindowKind.FirstValue, Lookback: null })
                yield return SyntaxFactory.ParseStatement($"{WindowValueType(step.Value!)}? {name}First = default;");
        }
    }

    private IEnumerable<StatementSyntax> AdvanceWindowState(
        ExecutionWindowStream windows,
        ExecutionRenderContext context
    )
    {
        var prefix = windows.Steps[0].Result.Name;
        var position = prefix + "Position";
        if (windows.Partition is { } key)
        {
            var value = RenderExpression(key, context).NormalizeWhitespace().ToFullString();
            yield return SyntaxFactory.ParseStatement($"var {prefix}Key = {value};");
            yield return SyntaxFactory.ParseStatement(
                $"if ({position} == 0 || {prefix}Partition != {prefix}Key) {{ {position}=0; {prefix}Partition={prefix}Key; }}"
            );
        }

        yield return SyntaxFactory.ParseStatement($"{position}=checked({position}+1);");
        foreach (var step in windows.Steps)
        {
            var name = step.Result.Name;
            if (step.Operation.Kind == StreamingWindowKind.RowNumber)
            {
                yield return SyntaxFactory.ParseStatement($"var {name} = {position};");
                continue;
            }

            var input = step.Value!;
            var capture = step.CaptureOwner + "Input";
            if (step.CaptureOwner == name)
            {
                var expression = RenderExpression(input, context).NormalizeWhitespace().ToFullString();
                yield return SyntaxFactory.ParseStatement($"{WindowValueType(input)}? {capture} = {expression};");
            }

            foreach (var statement in RenderWindowStep(step, position, capture))
                yield return statement;
        }
    }

    private static IEnumerable<StatementSyntax> RenderWindowStep(
        ExecutionWindowStep step,
        string position,
        string capture
    )
    {
        var name = step.Result.Name;
        var width = (step.Operation.Lookback.GetValueOrDefault() + 1).ToString(CultureInfo.InvariantCulture);
        var buffer = step.BufferOwner + "Buffer";
        var first = $"Math.Max(0L,{position}-{width})";
        if (step.BufferOwner == name)
            yield return SyntaxFactory.ParseStatement($"{buffer}[(int)(({position}-1)%{width})]={capture};");
        switch (step.Operation.Kind)
        {
            case StreamingWindowKind.Lag:
                yield return SyntaxFactory.ParseStatement(
                    $"var {name} = {position} < {width} ? default({WindowValueType(step.Value!)}?) : {buffer}[(int)({position}%{width})];"
                );
                break;
            case StreamingWindowKind.FirstValue when step.Operation.Lookback.HasValue:
                yield return SyntaxFactory.ParseStatement($"var {name} = {buffer}[(int)({first}%{width})];");
                break;
            case StreamingWindowKind.FirstValue:
                yield return SyntaxFactory.ParseStatement($"if({position}==1) {name}First = {capture};");
                yield return SyntaxFactory.ParseStatement($"var {name} = {name}First;");
                break;
            case StreamingWindowKind.Count:
            case StreamingWindowKind.Sum:
                var kernel = WindowAccumulator(step);
                if (step.Operation.Lookback.HasValue)
                {
                    yield return SyntaxFactory.ParseStatement($"{name}State=default;");
                    yield return SyntaxFactory.ParseStatement(
                        $"for(long {name}Index={first};{name}Index<{position};++{name}Index) {kernel}.Set(ref {name}State,{buffer}[(int)({name}Index%{width})]);"
                    );
                }
                else
                {
                    yield return SyntaxFactory.ParseStatement($"if({position}==1) {name}State=default;");
                    yield return SyntaxFactory.ParseStatement($"{kernel}.Set(ref {name}State,{capture});");
                }
                yield return SyntaxFactory.ParseStatement($"var {name}={kernel}.Get(in {name}State);");
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(step));
        }
    }
}
