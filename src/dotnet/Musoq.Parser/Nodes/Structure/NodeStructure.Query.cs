namespace Musoq.Parser.Nodes.Structure;

internal readonly partial struct NodeStructure<TSink>
{
    private void VisitQuery(Node node)
    {
        switch (node)
        {
            case QueryNode item:
                sink.Add(item.Select, nameof(item.Select));
                sink.Add(item.From, nameof(item.From));
                sink.Add(item.Where, nameof(item.Where));
                sink.Add(item.GroupBy, nameof(item.GroupBy));
                sink.Add(item.OrderBy, nameof(item.OrderBy));
                sink.Add(item.Skip, nameof(item.Skip));
                sink.Add(item.Take, nameof(item.Take));
                sink.Add(item.Window, nameof(item.Window));
                sink.Add(item.Qualify, nameof(item.Qualify));
                if (item is InternalQueryNode internalQuery)
                    sink.Add(internalQuery.Refresh, nameof(internalQuery.Refresh));
                return;
            case SelectNode item:
                sink.AddRange(item.Fields, nameof(item.Fields));
                return;
            case FieldNode item:
                sink.Add(item.Expression, nameof(item.Expression));
                return;
            case AllColumnsNode item:
                sink.AddRange(item.ReplaceItems, nameof(item.ReplaceItems));
                return;
            case StarReplaceItemNode item:
                sink.Add(item.Expression, nameof(item.Expression));
                return;
            case WhereNode item:
                sink.Add(item.Expression, nameof(item.Expression));
                return;
            case GroupByNode item:
                sink.AddRange(item.Fields, nameof(item.Fields));
                sink.Add(item.Having, nameof(item.Having));
                return;
            case HavingNode item:
                sink.Add(item.Expression, nameof(item.Expression));
                return;
            case QualifyNode item:
                sink.Add(item.Expression, nameof(item.Expression));
                return;
            case OrderByNode item:
                sink.AddRange(item.Fields, nameof(item.Fields));
                return;
            case WindowNode item:
                sink.AddRange(item.Definitions, nameof(item.Definitions));
                return;
            case WindowDefinitionNode item:
                sink.Add(item.Specification, nameof(item.Specification));
                return;
            case WindowFrameNode item:
                sink.Add(item.Start, nameof(item.Start));
                sink.Add(item.End, nameof(item.End));
                return;
            case WindowFunctionNode item:
                sink.Add(item.FunctionCall, nameof(item.FunctionCall));
                sink.Add(item.WindowSpecification, nameof(item.WindowSpecification));
                return;
            case WindowSpecificationNode item:
                sink.AddRange(item.PartitionFields, nameof(item.PartitionFields));
                sink.AddRange(item.OrderByFields, nameof(item.OrderByFields));
                sink.Add(item.Frame, nameof(item.Frame));
                return;
            default:
                VisitSource(node);
                return;
        }
    }
}
