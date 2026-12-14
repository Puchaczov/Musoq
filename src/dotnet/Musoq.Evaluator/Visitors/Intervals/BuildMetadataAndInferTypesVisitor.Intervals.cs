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
        if (function != IntervalFunction.Predicate && HasProviderOverload(node, args))
        {
            PushSemanticNode(args);
            return false;
        }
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
        var firstDuration = function == IntervalFunction.Predicate && IsDurationPair(args.Args[0], args.Args[1]);
        var secondDuration = function == IntervalFunction.Predicate && IsDurationPair(args.Args[2], args.Args[3]);
        var domain = IntervalDomain(args.Args, node, firstDuration, secondDuration);
        ReadOnlySpan<decimal?> constants =
        [
            IntervalConstant(args.Args[0]),
            IntervalConstant(args.Args[1]),
            IntervalConstant(args.Args[2]),
            IntervalConstant(args.Args[3]),
        ];
        for (int i = 0; i < 4; i += 2)
        {
            if (constants[i] is { } a && constants[i + 1] is { } b && a > b)
                IntervalError(
                    DiagnosticCode.MQ3123_ReversedInterval,
                    $"The {(i == 0 ? "first" : "second")} interval starts at {a}, after its end {b}. Check endpoint order.",
                    args.Args[i + 1].HasSpan ? args.Args[i + 1] : node,
                    args.Args[i]
                );
        }
        if (DiagnosticContext is { HasErrors: false } context)
            AdviseInterval(context, node, args.Args, constants);
        if ((firstDuration || secondDuration) && (domain == typeof(DateTime) || domain == typeof(DateTimeOffset)))
            PushDurationPredicate(node, args, domain, firstDuration, secondDuration);
        else
            BindIntervalDomain(domain, node, args, function);
        return true;
    }

    private bool HasProviderOverload(AccessMethodNode node, ArgsListNode args)
    {
        var identifier = GetCurrentMethodResolutionIdentifier();
        if (string.IsNullOrWhiteSpace(identifier) && SourceArgumentContext is null)
            return false;
        if (
            _sourceBinding.UsedSchemasQuantity > 1
            && !string.IsNullOrWhiteSpace(identifier)
            && !TryResolveSingleVisibleMethodContext(identifier, out _)
        )
            return TryInferNonAggregateMethodContext(identifier, node, args, out _)
                || TryInferAggregateMethodContext(identifier, node, args, out _);

        var context = ResolveMethodContext(node, args);
        var schema = context.SchemaTablePair.Schema;
        var types = BuildMetadataAndInferTypesVisitorUtilities.GetArgumentTypes(args);
        var name = node.IsDistinct ? node.Name + "Distinct" : node.Name;
        if (TryResolveAggregateDeclarationMethod(name, types, args, context, out _))
            return true;
        if (node.IsDistinct)
            return false;
        return schema.TryResolveMethod(name, types, context.EntityType, out _)
            || schema.TryResolveRawMethod(name, types, out _)
            || ScalarCallableArgumentProof.NarrowStrictCasts(args) is { } narrowed
                && ScalarCallableArgumentProof.TryResolveGeneric(
                    schema,
                    name,
                    BuildMetadataAndInferTypesVisitorUtilities.GetArgumentTypes(narrowed),
                    context.EntityType,
                    out _
                );
    }

    private static Type? EndpointType(Node endpoint) =>
        endpoint is NullNode || endpoint.ReturnType is not { } type ? null : Nullable.GetUnderlyingType(type) ?? type;

    private static bool IsDurationPair(Node start, Node end) =>
        EndpointType(start) is { } t
        && (t == typeof(DateTime) || t == typeof(DateTimeOffset))
        && EndpointType(end) == typeof(TimeSpan);

    private void PushDurationPredicate(AccessMethodNode node, ArgsListNode args, Type domain, bool first, bool second)
    {
        for (int i = 0; i < 4; i++)
            if (args.Args[i] is NullNode missing)
                args.Args[i] = new NullNode(
                    domain == typeof(DateTime) ? typeof(DateTime?) : typeof(DateTimeOffset?),
                    missing.Span
                );
        Delegate operation = (domain == typeof(DateTime), first, second) switch
        {
            (true, true, false) => (Func<DateTime?, TimeSpan?, DateTime?, DateTime?, bool?>)
                IntervalOperations.OverlapsDuration,
            (true, false, true) => (Func<DateTime?, DateTime?, DateTime?, TimeSpan?, bool?>)
                IntervalOperations.OverlapsDuration,
            (true, true, true) => (Func<DateTime?, TimeSpan?, DateTime?, TimeSpan?, bool?>)
                IntervalOperations.OverlapsDuration,
            (false, true, false) => (Func<DateTimeOffset?, TimeSpan?, DateTimeOffset?, DateTimeOffset?, bool?>)
                IntervalOperations.OverlapsDuration,
            (false, false, true) => (Func<DateTimeOffset?, DateTimeOffset?, DateTimeOffset?, TimeSpan?, bool?>)
                IntervalOperations.OverlapsDuration,
            (false, true, true) => (Func<DateTimeOffset?, TimeSpan?, DateTimeOffset?, TimeSpan?, bool?>)
                IntervalOperations.OverlapsDuration,
            _ => throw new InvalidOperationException("Expected timestamp and duration."),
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

    private void BindIntervalDomain(Type domain, AccessMethodNode node, ArgsListNode args, IntervalFunction function)
    {
        if (domain == typeof(DateTime))
            PushInterval<DateTime, TimeSpan>(node, args, function, IntervalOperations.OverlapDuration);
        else if (domain == typeof(DateTimeOffset))
            PushInterval<DateTimeOffset, TimeSpan>(node, args, function, IntervalOperations.OverlapDuration);
        else if (domain == typeof(TimeSpan))
            PushInterval<TimeSpan, TimeSpan>(node, args, function, IntervalOperations.OverlapDuration);
        else if (domain == typeof(DateOnly))
            PushInterval<DateOnly, TimeSpan>(node, args, function, IntervalOperations.OverlapDuration);
        else if (domain == typeof(TimeOnly))
            PushInterval<TimeOnly, TimeSpan>(node, args, function, IntervalOperations.OverlapDuration);
        else if (domain == typeof(double))
            PushInterval<double, double>(node, args, function, IntervalOperations.OverlapDuration);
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

    private Type IntervalDomain(Node[] args, Node node, bool firstDuration = false, bool secondDuration = false)
    {
        Type? domain = null;
        for (int i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if ((i == 1 && firstDuration) || (i == 3 && secondDuration) || EndpointType(arg) is not { } type)
                continue;
            if (type == typeof(float))
                type = typeof(double);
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
                (
                    type == typeof(DateTime)
                    || type == typeof(DateTimeOffset)
                    || type == typeof(TimeSpan)
                    || type == typeof(DateOnly)
                    || type == typeof(TimeOnly)
                    || type == typeof(double)
                ) && (domain == null || domain == type)
            )
            {
                domain = type;
                continue;
            }
            IntervalError(
                DiagnosticCode.MQ3007_InvalidOperandTypes,
                $"Interval endpoint '{arg}' has incompatible type {type.Name}. Use exact numbers, floating-point numbers or one temporal type throughout.",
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
            IntervalFunction.Predicate when typeof(T) == typeof(double) => (Func<
                double?,
                double?,
                double?,
                double?,
                bool?
            >)
                IntervalOperations.FloatingOverlaps,
            IntervalFunction.Start when typeof(T) == typeof(double) => (Func<
                double?,
                double?,
                double?,
                double?,
                double?
            >)
                IntervalOperations.FloatingStart,
            IntervalFunction.End when typeof(T) == typeof(double) => (Func<double?, double?, double?, double?, double?>)
                IntervalOperations.FloatingEnd,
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
}
