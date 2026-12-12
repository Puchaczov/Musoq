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
        var domain = IntervalDomain(args.Args, node);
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
}
