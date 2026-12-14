using System.Linq;
using Musoq.Evaluator.Helpers;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Nodes;
using Musoq.Plugins;

namespace Musoq.Evaluator.Visitors;

public partial class BuildMetadataAndInferTypesVisitor
{
    private void BindSetOperation<T, D>(
        AccessMethodNode node,
        ArgsListNode args,
        ValueOperation op,
        Func<IntervalSet<T>?, D?> duration
    )
        where T : struct, IComparable<T>
        where D : struct
    {
        bool singleIntersection =
            op == ValueOperation.Intersection
            && args.Args.All(x => x is NullNode || EndpointType(x) == typeof(Interval<T>));
        bool point = op == ValueOperation.Contains && EndpointType(args.Args[1]) == typeof(T);
        for (int i = 0; i < args.Args.Length; i++)
        {
            if (i == 1 && point)
                break;
            var arg = args.Args[i];
            if (arg is NullNode)
                args.Args[i] = new NullNode(
                    singleIntersection ? typeof(Interval<T>?) : typeof(IntervalSet<T>?),
                    arg.Span
                );
            else if (EndpointType(arg) == typeof(Interval<T>))
            {
                if (singleIntersection)
                    continue;
                Func<Interval<T>?, IntervalSet<T>?> convert = IntervalOperations.ToSet<T>;
                args.Args[i] = new AccessMethodNode(
                    new Musoq.Parser.Tokens.FunctionToken("ToSet", arg.Span),
                    new ArgsListNode([arg]),
                    null,
                    false,
                    convert.Method,
                    string.Empty,
                    arg.Span
                );
            }
            else if (EndpointType(arg) != typeof(IntervalSet<T>))
            {
                IntervalError(
                    DiagnosticCode.MQ3007_InvalidOperandTypes,
                    "Interval algebra requires matching endpoint types.",
                    arg
                );
                PushSemanticNode(new NullNode(typeof(int?), arg.Span));
                return;
            }
        }
        Delegate target = op switch
        {
            ValueOperation.Intersection when singleIntersection => (Func<Interval<T>?, Interval<T>?, Interval<T>?>)
                IntervalOperations.Intersection<T>,
            ValueOperation.Intersection => (Func<IntervalSet<T>?, IntervalSet<T>?, IntervalSet<T>?>)
                IntervalOperations.SetIntersection<T>,
            ValueOperation.Difference => (Func<IntervalSet<T>?, IntervalSet<T>?, IntervalSet<T>?>)
                IntervalOperations.SetDifference<T>,
            ValueOperation.SymmetricDifference => (Func<IntervalSet<T>?, IntervalSet<T>?, IntervalSet<T>?>)
                IntervalOperations.SetSymmetricDifference<T>,
            ValueOperation.Union => (Func<IntervalSet<T>?, IntervalSet<T>?, IntervalSet<T>?>)
                IntervalOperations.SetUnion<T>,
            ValueOperation.Count => (Func<IntervalSet<T>?, int?>)IntervalOperations.IntervalCount<T>,
            ValueOperation.Empty => (Func<IntervalSet<T>?, bool?>)IntervalOperations.IsEmpty<T>,
            ValueOperation.Length => duration,
            ValueOperation.Contains when point => (Func<IntervalSet<T>?, T?, bool?>)IntervalOperations.ContainsPoint<T>,
            ValueOperation.Contains => (Func<IntervalSet<T>?, IntervalSet<T>?, bool?>)IntervalOperations.SetContains<T>,
            ValueOperation.Overlaps => (Func<IntervalSet<T>?, IntervalSet<T>?, bool?>)IntervalOperations.SetOverlaps<T>,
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
