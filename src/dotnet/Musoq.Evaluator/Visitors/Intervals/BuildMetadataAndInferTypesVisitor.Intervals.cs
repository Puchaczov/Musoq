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
    private enum IntervalFunction
    {
        Predicate,
        Start,
        End,
        Duration,
    }

    private static IntervalFunction? ResolveIntervalFunction(AccessMethodNode node)
    {
        if (node.FunctionToken is IntervalPredicateToken)
            return IntervalFunction.Predicate;
        if (!string.IsNullOrEmpty(node.Alias))
            return null;
        if (node.Name.Equals(nameof(IntervalOperations.OverlapStart), StringComparison.OrdinalIgnoreCase))
            return IntervalFunction.Start;
        if (node.Name.Equals(nameof(IntervalOperations.OverlapEnd), StringComparison.OrdinalIgnoreCase))
            return IntervalFunction.End;
        if (node.Name.Equals(nameof(IntervalOperations.OverlapDuration), StringComparison.OrdinalIgnoreCase))
            return IntervalFunction.Duration;
        return null;
    }

    private bool TryBindInterval(AccessMethodNode node)
    {
        if (ResolveIntervalFunction(node) is not { } function)
            return false;
        var args = GetAndValidateArgs(node);
        DiscardUnsupportedIntrinsicFilter(node);
        if (
            args.Args.Length != 4
            || node.IsDistinct
            || node.HasFilter
            || node.Arguments.HasNamedArguments
            || node.TypeParameter != null
        )
        {
            IntervalError(
                DiagnosticCode.MQ3087_InvalidCallableArity,
                $"{node.Name} requires four positional endpoints without DISTINCT or FILTER.",
                node
            );
            PushSemanticNode(new NullNode(typeof(int?), node.Span));
            return true;
        }
        var domain = IntervalDomain(args.Args, node);
        for (int i = 0; i < 4; i += 2)
        {
            if (IntervalConstant(args.Args[i]) is { } a && IntervalConstant(args.Args[i + 1]) is { } b && a > b)
                IntervalError(
                    DiagnosticCode.MQ3123_ReversedInterval,
                    $"The {(i == 0 ? "first" : "second")} interval starts at {a}, after its end {b}. Check endpoint order.",
                    node
                );
        }
        if (DiagnosticContext is { HasErrors: false } context)
            AdviseInterval(context, node, args.Args);
        BindIntervalDomain(domain, node, args, function);
        return true;
    }

    private void BindIntervalDomain(Type domain, AccessMethodNode node, ArgsListNode args, IntervalFunction function)
    {
        if (domain == typeof(DateTime))
            PushInterval<DateTime, TimeSpan>(node, args, function, IntervalOperations.OverlapDuration);
        else if (domain == typeof(DateTimeOffset))
            PushInterval<DateTimeOffset, TimeSpan>(node, args, function, IntervalOperations.OverlapDuration);
        else if (domain == typeof(TimeSpan))
            PushInterval<TimeSpan, TimeSpan>(node, args, function, IntervalOperations.OverlapDuration);
        else if (domain == typeof(decimal))
            PushInterval<decimal, decimal>(node, args, function, IntervalOperations.OverlapDuration);
        else if (domain == typeof(int))
            PushInterval<int, long>(node, args, function, IntervalOperations.OverlapDuration);
        else if (
            Array.Exists(args.Args, static arg => arg.ReturnType == typeof(long) || arg.ReturnType == typeof(long?))
        )
            PushInterval<long, decimal>(node, args, function, IntervalOperations.OverlapDuration);
        else
            PushInterval<long, long>(node, args, function, IntervalOperations.OverlapDuration32);
    }

    // Interval validation also runs when optimizer constant folding is disabled.
    // Never call a provider method or speculate about a runtime parameter.
    private static decimal? IntervalConstant(Node node)
    {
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
        catch (ArithmeticException)
        {
            // Preserve the arithmetic diagnostic from the normal expression pipeline.
            return null;
        }
    }

    private void AdviseInterval(DiagnosticContext context, Node node, Node[] args)
    {
        int? Compare(Node a, Node b)
        {
            if (IntervalConstant(a) is { } x && IntervalConstant(b) is { } y)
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
        else if (Compare(args[0], args[1]) == 0 || Compare(args[2], args[3]) == 0)
            Warn(
                DiagnosticCode.MQ5011_ContradictoryCondition,
                "Equal start and end describe an empty interval. It cannot overlap.",
                "For a point, compare start <= point AND point < end."
            );
        else if (Compare(args[1], args[2]) <= 0 || Compare(args[3], args[0]) <= 0)
            Warn(
                DiagnosticCode.MQ5011_ContradictoryCondition,
                "These half-open intervals are disjoint or only touch.",
                "Check the endpoints. Use an inclusive comparison if touching should count."
            );
    }

    private Type IntervalDomain(Node[] args, Node node)
    {
        Type? domain = null;
        foreach (var arg in args)
        {
            if (arg is NullNode)
                continue;
            var type = Nullable.GetUnderlyingType(arg.ReturnType!) ?? arg.ReturnType!;
            var numeric = NumericDomain(type);
            if (numeric != null && (domain == null || NumericDomain(domain) != null))
            {
                if (domain == typeof(decimal) || numeric == typeof(decimal))
                    domain = typeof(decimal);
                else if (domain == typeof(long) || numeric == typeof(long))
                    domain = typeof(long);
                else
                    domain = typeof(int);
                continue;
            }
            if (
                (type == typeof(DateTime) || type == typeof(DateTimeOffset) || type == typeof(TimeSpan))
                && (domain == null || domain == type)
            )
            {
                domain = type;
                continue;
            }
            IntervalError(
                DiagnosticCode.MQ3007_InvalidOperandTypes,
                $"Interval endpoint '{arg}' has incompatible type {type.Name}. Use exact numbers or one temporal type (DateTime, DateTimeOffset or TimeSpan) throughout.",
                arg.Span.IsEmpty ? node : arg
            );
            return typeof(int);
        }
        if (domain == null)
            IntervalError(
                DiagnosticCode.MQ3007_InvalidOperandTypes,
                "Cannot infer an interval type from four NULLs. Supply a typed endpoint.",
                node
            );
        return domain ?? typeof(int);
    }

    private static Type? NumericDomain(Type type)
    {
        if (
            type == typeof(int)
            || type == typeof(short)
            || type == typeof(byte)
            || type == typeof(sbyte)
            || type == typeof(ushort)
        )
            return typeof(int);
        if (type == typeof(long) || type == typeof(uint))
            return typeof(long);
        if (type == typeof(decimal) || type == typeof(ulong))
            return typeof(decimal);
        return null;
    }

    private void PushInterval<T, TDuration>(
        AccessMethodNode node,
        ArgsListNode args,
        IntervalFunction function,
        Func<T?, T?, T?, T?, TDuration?> duration
    )
        where T : struct, IComparable<T>
        where TDuration : struct
    {
        for (int i = 0; i < args.Args.Length; i++)
            if (args.Args[i] is NullNode n)
                args.Args[i] = new NullNode(typeof(T?), n.Span);
        // The scalar AST requires method metadata. A closed typed delegate keeps binding static.
        Delegate operation = function switch
        {
            IntervalFunction.Predicate => (Func<T?, T?, T?, T?, bool?>)IntervalOperations.Overlaps<T>,
            IntervalFunction.Start => (Func<T?, T?, T?, T?, T?>)IntervalOperations.OverlapStart<T>,
            IntervalFunction.End => (Func<T?, T?, T?, T?, T?>)IntervalOperations.OverlapEnd<T>,
            IntervalFunction.Duration => duration,
            _ => throw new ArgumentOutOfRangeException(nameof(function)),
        };
        PushSemanticNode(
            new AccessMethodNode(
                node.FunctionToken,
                args,
                null,
                false,
                operation.Method,
                string.Empty,
                node.Span
            ).WithFullSpan(node.FullSpan)
        );
    }

    private void IntervalError(DiagnosticCode code, string message, Node node)
    {
        var suggestion = code switch
        {
            DiagnosticCode.MQ3087_InvalidCallableArity => "Pass (start1, end1, start2, end2).",
            DiagnosticCode.MQ3123_ReversedInterval => "Place the lower endpoint first.",
            _ => "Use exact numeric endpoints or convert all endpoints to the same temporal type.",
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
        DiagnosticContext.ReportException(error);
    }
}
