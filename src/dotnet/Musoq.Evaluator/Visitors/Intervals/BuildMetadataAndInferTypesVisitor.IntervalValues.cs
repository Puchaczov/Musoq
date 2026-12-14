using Musoq.Evaluator.Helpers;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Nodes;
using Musoq.Parser.Tokens;
using Musoq.Plugins;

namespace Musoq.Evaluator.Visitors;

public partial class BuildMetadataAndInferTypesVisitor
{
    private enum ValueOperation
    {
        Construct,
        Start,
        End,
        Length,
        Empty,
        Contains,
        Overlaps,
        Count,
        Intersection,
        Union,
        Difference,
        SymmetricDifference,
    }

    private static readonly System.Collections.Generic.Dictionary<string, ValueOperation> IntervalFunctions = new(
        StringComparer.OrdinalIgnoreCase
    )
    {
        ["Interval"] = ValueOperation.Construct,
        ["IntervalStart"] = ValueOperation.Start,
        ["IntervalEnd"] = ValueOperation.End,
        ["Duration"] = ValueOperation.Length,
        ["IsEmpty"] = ValueOperation.Empty,
        ["IntervalContains"] = ValueOperation.Contains,
        ["IntervalCount"] = ValueOperation.Count,
        ["Intersection"] = ValueOperation.Intersection,
        ["IntervalUnion"] = ValueOperation.Union,
        ["Difference"] = ValueOperation.Difference,
        ["SymmetricDifference"] = ValueOperation.SymmetricDifference,
    };

    private bool RejectIntervalOrdering(Node expression)
    {
        if (IntervalValues.Domain(expression.ReturnType) == null)
            return false;
        IntervalError(
            DiagnosticCode.MQ3007_InvalidOperandTypes,
            "Intervals have no implicit ordering. Order by IntervalStart, IntervalEnd or Duration.",
            expression
        );
        return true;
    }

    private bool TryBindIntervalValue(AccessMethodNode node)
    {
        ValueOperation op;
        if (node.FunctionToken is IntervalPredicateToken && node.Arguments.Args.Length == 2)
            op = ValueOperation.Overlaps;
        else if (!string.IsNullOrEmpty(node.Alias) || !IntervalFunctions.TryGetValue(node.Name, out op))
            return false;
        if (op == ValueOperation.Union && node.Arguments.Args.Length == 1)
            return false;
        var args = GetAndValidateArgs(node);
        if (
            op != ValueOperation.Overlaps
            && node.FunctionToken is not IntervalPairToken
            && HasProviderOverload(node, args)
        )
        {
            PushSemanticNode(args);
            return false;
        }
        DiscardUnsupportedIntrinsicFilter(node);
        int arity = op
            is ValueOperation.Start
                or ValueOperation.End
                or ValueOperation.Length
                or ValueOperation.Empty
                or ValueOperation.Count
            ? 1
            : 2;
        if (
            args.Args.Length != arity
            || node.IsDistinct
            || node.HasFilter
            || node.Arguments.HasNamedArguments
            || node.TypeParameter != null
        )
        {
            IntervalError(
                DiagnosticCode.MQ3087_InvalidCallableArity,
                $"{node.Name} expects {arity} positional argument(s).",
                node
            );
            PushSemanticNode(new NullNode(typeof(int?), node.Span));
            return true;
        }
        var a = args.Args[0];
        Type? domain;
        if (op == ValueOperation.Construct)
        {
            domain = IntervalDomain(args.Args, node);
            if (IntervalConstant(a) is { } lo && IntervalConstant(args.Args[1]) is { } hi && lo > hi)
                IntervalError(
                    DiagnosticCode.MQ3123_ReversedInterval,
                    "The interval starts after its end.",
                    args.Args[1],
                    a
                );
        }
        else
        {
            domain = IntervalValues.Domain(EndpointType(a));
            if (domain == null && a is NullNode && arity == 2)
                domain = IntervalValues.Domain(EndpointType(args.Args[1]));
        }
        if (domain == typeof(int))
            BindValue<int, long>(IntervalOperations.Duration, IntervalOperations.Duration);
        else if (domain == typeof(long))
            BindValue<long, decimal>(IntervalOperations.Duration, IntervalOperations.Duration);
        else if (domain == typeof(decimal))
            BindValue<decimal, decimal>(IntervalOperations.Duration, IntervalOperations.Duration);
        else if (domain == typeof(double))
            BindValue<double, double>(IntervalOperations.Duration, IntervalOperations.Duration);
        else if (domain == typeof(DateTime))
            BindValue<DateTime, TimeSpan>(IntervalOperations.Duration, IntervalOperations.Duration);
        else if (domain == typeof(DateTimeOffset))
            BindValue<DateTimeOffset, TimeSpan>(IntervalOperations.Duration, IntervalOperations.Duration);
        else if (domain == typeof(DateOnly))
            BindValue<DateOnly, TimeSpan>(IntervalOperations.Duration, IntervalOperations.Duration);
        else if (domain == typeof(TimeOnly))
            BindValue<TimeOnly, TimeSpan>(IntervalOperations.Duration, IntervalOperations.Duration);
        else if (domain == typeof(TimeSpan))
            BindValue<TimeSpan, TimeSpan>(IntervalOperations.Duration, IntervalOperations.Duration);
        else
            Reject();
        return true;

        void Reject()
        {
            IntervalError(
                DiagnosticCode.MQ3007_InvalidOperandTypes,
                $"{node.Name} requires compatible intervals. Construct an Interval(start,end) with matching endpoint types.",
                node
            );
            PushSemanticNode(new NullNode(typeof(int?), node.Span));
        }
        void BindValue<T, D>(Func<Interval<T>?, D?> duration, Func<IntervalSet<T>?, D?> setDuration)
            where T : struct, IComparable<T>
            where D : struct
        {
            if (
                op
                    is ValueOperation.Count
                        or ValueOperation.Intersection
                        or ValueOperation.Union
                        or ValueOperation.Difference
                        or ValueOperation.SymmetricDifference
                || IntervalValues.SetDomain(EndpointType(a)) != null
                || arity == 2 && IntervalValues.SetDomain(EndpointType(args.Args[1])) != null
            )
            {
                if (op is ValueOperation.Start or ValueOperation.End or ValueOperation.Construct)
                {
                    Reject();
                    return;
                }
                BindSetOperation(node, args, op, setDuration);
                return;
            }
            if (
                op != ValueOperation.Construct
                && arity == 2
                && args.Args[1] is not NullNode
                && EndpointType(args.Args[1]) != typeof(Interval<T>)
                && !(op == ValueOperation.Contains && EndpointType(args.Args[1]) == typeof(T))
            )
            {
                Reject();
                return;
            }
            for (int i = 0; i < arity; i++)
                if (args.Args[i] is NullNode n)
                    args.Args[i] = new NullNode(
                        op == ValueOperation.Construct ? typeof(T?) : typeof(Interval<T>?),
                        n.Span
                    );
            Delegate target = op switch
            {
                ValueOperation.Construct => (Func<T?, T?, Interval<T>?>)IntervalOperations.Create<T>,
                ValueOperation.Start => (Func<Interval<T>?, T?>)IntervalOperations.IntervalStart<T>,
                ValueOperation.End => (Func<Interval<T>?, T?>)IntervalOperations.IntervalEnd<T>,
                ValueOperation.Length => duration,
                ValueOperation.Empty => (Func<Interval<T>?, bool?>)IntervalOperations.IsEmpty<T>,
                ValueOperation.Contains when EndpointType(args.Args[1]) == typeof(T) => (Func<Interval<T>?, T?, bool?>)
                    IntervalOperations.ContainsPoint<T>,
                ValueOperation.Contains => (Func<Interval<T>?, Interval<T>?, bool?>)IntervalOperations.ContainsRange<T>,
                ValueOperation.Overlaps => (Func<Interval<T>?, Interval<T>?, bool?>)IntervalOperations.Intersects<T>,
                _ => throw new ArgumentOutOfRangeException(nameof(op)),
            };
            PushSemanticNode(
                new AccessMethodNode(
                    node.FunctionToken,
                    args,
                    null,
                    false,
                    target.Method,
                    string.Empty,
                    node.Span
                ).WithFullSpan(node.FullSpan)
            );
        }
    }
}
