namespace Musoq.Parser.Nodes.Structure;

internal readonly partial struct NodeStructure<TSink>
{
    private void VisitExpression(Node node)
    {
        switch (node)
        {
            case DotNode item:
                sink.Add(item.Root, nameof(item.Root));
                sink.Add(item.Expression, nameof(item.Expression));
                return;
            case UnaryNode item:
                sink.Add(item.Expression, nameof(item.Expression));
                return;
            case ArrayLiteralNode item:
                sink.AddRange(item.Elements, nameof(item.Elements));
                return;
            case RecordLiteralNode item:
                for (var i = 0; i < item.Fields.Count; i++)
                    sink.At(nameof(item.Fields), i).Add(item.Fields[i].Expression, nameof(RecordFieldNode.Expression));
                return;
            case ArgsListNode item:
                sink.AddRange(item.Args, nameof(item.Args));
                return;
            case ArrayIndexNode item:
                sink.Add(item.Array, nameof(item.Array));
                sink.Add(item.Index, nameof(item.Index));
                return;
            case CaseNode item:
                for (var i = 0; i < item.WhenThenPairs.Length; i++)
                {
                    var pair = sink.At(nameof(item.WhenThenPairs), i);
                    pair.Add(item.WhenThenPairs[i].When, "Item1");
                    pair.Add(item.WhenThenPairs[i].Then, "Item2");
                }
                sink.Add(item.Else, nameof(item.Else));
                return;
            case AccessCallChainNode item:
                for (var i = 0; i < item.Props.Length; i++)
                    sink.At(nameof(item.Props), i).Add(item.Props[i].Arg as Node, "Item2");
                return;
            case AccessMethodNode item:
                sink.Add(item.Arguments, nameof(item.Arguments));
                sink.Add(item.ExtraAggregateArguments, nameof(item.ExtraAggregateArguments));
                sink.Add(item.FilterExpression, nameof(item.FilterExpression));
                return;
            case BetweenNode item:
                sink.Add(item.Expression, nameof(item.Expression));
                sink.Add(item.Min, nameof(item.Min));
                sink.Add(item.Max, nameof(item.Max));
                return;
            case CastNode item:
                sink.Add(item.Expression, nameof(item.Expression));
                return;
            case IsNullNode item:
                sink.Add(item.Expression, nameof(item.Expression));
                return;
            case QuantifiedSubqueryNode item:
                sink.Add(item.Left, nameof(item.Left));
                sink.Add(item.Subquery, nameof(item.Subquery));
                return;
            case ExistsQueryNode item:
                sink.Add(item.Subquery, nameof(item.Subquery));
                return;
            case InQueryNode item:
                sink.Add(item.Left, nameof(item.Left));
                sink.Add(item.Subquery, nameof(item.Subquery));
                return;
            case ScalarSubqueryNode item:
                sink.Add(item.Subquery, nameof(item.Subquery));
                return;
            case RowPresenceNode item:
                sink.Add(item.Expression, nameof(item.Expression));
                return;
            case ShortCircuitingNodeLeft item:
                sink.Add(item.Expression, nameof(item.Expression));
                return;
            case ShortCircuitingNodeRight item:
                sink.Add(item.Expression, nameof(item.Expression));
                return;
            default:
                VisitStatement(node);
                return;
        }
    }
}
