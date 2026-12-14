using Musoq.Evaluator.Exceptions;
using Musoq.Evaluator.Helpers;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Nodes;
using Musoq.Parser.Tokens;
using Musoq.Schema;

namespace Musoq.Evaluator.Visitors;

public partial class BuildMetadataAndInferTypesVisitor
{
    // Interval validation also runs when optimizer constant folding is disabled.
    // Never call a provider method or speculate about a runtime parameter.
    private decimal? IntervalConstant(Node node)
    {
        if (
            node is ScriptVariableReferenceNode variable
            && _scriptVariables.DefinitionsByName.TryGetValue(variable.Name, out var definition)
            && definition.Value is { } value
            && NumericDomain(value.GetType()) is not null
        )
            return Convert.ToDecimal(value);
        if (
            node is CastNode { ReturnType: { } target } cast
            && NumericDomain(Nullable.GetUnderlyingType(target) ?? target) is not null
            && IntervalConstant(cast.Expression) is { } operand
        )
        {
            var destination = Nullable.GetUnderlyingType(target) ?? target;
            if (destination == typeof(decimal))
                return operand;
            if (decimal.Truncate(operand) != operand)
                return null;
            try
            {
                return Convert.ToDecimal(
                    Convert.ChangeType(operand, destination, System.Globalization.CultureInfo.InvariantCulture)
                );
            }
            catch (OverflowException)
            {
                IntervalError(
                    DiagnosticCode.MQ3032_ArithmeticOverflow,
                    "The interval endpoint exceeds the target type.",
                    cast
                );
                return null;
            }
        }
        if (node is NumericLiteralNode literal && NumericDomain(literal.ReturnType!) != null)
            return Convert.ToDecimal(literal.ObjValue);
        if (node is not BinaryNode binary || node.ReturnType is not { } type || NumericDomain(type) == null)
            return null;
        ConstantOperatorKind? kind = node switch
        {
            AddNode => ConstantOperatorKind.Add,
            HyphenNode => ConstantOperatorKind.Subtract,
            StarNode => ConstantOperatorKind.Multiply,
            FSlashNode => ConstantOperatorKind.Divide,
            ModuloNode => ConstantOperatorKind.Modulo,
            _ => null,
        };
        if (
            !kind.HasValue
            || IntervalConstant(binary.Left) is not { } left
            || IntervalConstant(binary.Right) is not { } right
        )
            return null;
        try
        {
            return Convert.ToDecimal(ConstantOperatorEvaluator.EvaluateNumeric(kind.Value, left, right, type));
        }
        catch (OverflowException)
        {
            IntervalError(
                DiagnosticCode.MQ3032_ArithmeticOverflow,
                "The interval endpoint overflows during constant evaluation.",
                node
            );
            return null;
        }
        catch (ArithmeticException)
        {
            // Preserve the arithmetic diagnostic from the normal expression pipeline.
            return null;
        }
    }

    private void AdviseInterval(DiagnosticContext context, Node node, Node[] args, ReadOnlySpan<decimal?> values)
    {
        int? Compare(int left, int right, ReadOnlySpan<decimal?> constants)
        {
            var a = args[left];
            var b = args[right];
            if (constants[left] is { } x && constants[right] is { } y)
                return x.CompareTo(y);
            if (
                a is AccessColumnNode l
                && b is AccessColumnNode r
                && l.Alias == r.Alias
                && l.Name == r.Name
                && HasStableSourceColumn(l, requireOptional: false)
            )
                return 0;
            return null;
        }

        void Warn(DiagnosticCode code, string message, string repair)
        {
            Diagnostic warning;
            if (context.SourceText is { } source)
                warning = Diagnostic.Warning(
                    code,
                    message,
                    source.GetLocation(node.Span.Start),
                    source.GetLocation(node.Span.End)
                );
            else
                warning = Diagnostic.Warning(code, message, node.Span);
            context.AddRange([warning.WithSuggestedFix(DiagnosticAction.Suggestion(repair))]);
        }

        if (Array.Exists(args, static n => n is NullNode))
            Warn(
                DiagnosticCode.MQ5017_NullComparison,
                "A NULL endpoint makes the interval result unknown.",
                "Supply a bound or check for missing values explicitly."
            );
        else if (Compare(0, 1, values) == 0 || Compare(2, 3, values) == 0)
            Warn(
                DiagnosticCode.MQ5011_ContradictoryCondition,
                "Equal start and end describe an empty interval. It cannot overlap.",
                "For a point, compare start <= point AND point < end."
            );
        else if (Compare(1, 2, values) <= 0 || Compare(3, 0, values) <= 0)
            Warn(
                DiagnosticCode.MQ5011_ContradictoryCondition,
                "These half-open intervals are disjoint or only touch.",
                "Check the endpoints. Use an inclusive comparison if touching should count."
            );
    }

    private void IntervalError(DiagnosticCode code, string message, Node node, Node? related = null)
    {
        var suggestion = code switch
        {
            DiagnosticCode.MQ3032_ArithmeticOverflow => "Widen the operands before calculating the endpoint.",
            DiagnosticCode.MQ3087_InvalidCallableArity => "Pass (start1, end1, start2, end2).",
            DiagnosticCode.MQ3123_ReversedInterval => "Place the lower endpoint first.",
            _ => "Convert all endpoints to exact numbers, floating-point numbers or the same temporal type.",
        };
        var error = new VisitorException(
            VisitorName,
            "BindInterval",
            message,
            code,
            node.SpanOrEmpty(),
            suggestedFixes: [DiagnosticAction.Suggestion(suggestion)]
        );
        if (DiagnosticContext == null)
            throw error;
        if (related is { HasSpan: true } && DiagnosticContext.SourceText is { } source)
        {
            var diagnostic = Diagnostic
                .Error(code, message, source.GetLocation(node.Span.Start), source.GetLocation(node.Span.End))
                .WithRelatedLocation(
                    new DiagnosticRelatedLocation(
                        source.GetLocation(related.Span.Start),
                        source.GetLocation(related.Span.End),
                        "Interval starts here."
                    )
                )
                .WithSuggestedFix(DiagnosticAction.Suggestion(suggestion));
            DiagnosticContext.AddRange([diagnostic]);
        }
        else
            DiagnosticContext.ReportException(error);
    }
}
