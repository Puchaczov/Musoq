using Musoq.Parser.Nodes.From;

namespace Musoq.Parser.Nodes.Structure;

internal readonly partial struct NodeStructure<TSink>
{
    private void VisitSource(Node node)
    {
        switch (node)
        {
            case AccessMethodFromNode item:
                sink.Add(item.AccessMethod, nameof(item.AccessMethod));
                return;
            case AliasedFromNode item:
                sink.Add(item.Args, nameof(item.Args));
                return;
            case ApplyInMemoryWithSourceTableFromNode item:
                sink.Add(item.SourceTable, nameof(item.SourceTable));
                return;
            case ApplyNode item:
                sink.Add(item.Apply, nameof(item.Apply));
                return;
            case ApplySourcesTableFromNode item:
                sink.Add(item.First, nameof(item.First));
                sink.Add(item.Second, nameof(item.Second));
                return;
            case BinaryFromNode item:
                sink.Add(item.Source, nameof(item.Source));
                sink.Add(item.With, nameof(item.With));
                if (item is JoinFromNode join)
                {
                    sink.Add(join.Expression, nameof(join.Expression));
                    sink.Add(join.TieBreak, nameof(join.TieBreak));
                }
                return;
            case DerivedTableFromNode item:
                sink.Add(item.Query, nameof(item.Query));
                return;
            case ExpressionFromNode item:
                sink.Add(item.Expression, nameof(item.Expression));
                return;
            case InterpretFromNode item:
                sink.Add(item.InterpretCall, nameof(item.InterpretCall));
                return;
            case JoinInMemoryWithSourceTableFromNode item:
                sink.Add(item.SourceTable, nameof(item.SourceTable));
                sink.Add(item.Expression, nameof(item.Expression));
                sink.Add(item.TieBreak, nameof(item.TieBreak));
                return;
            case JoinNode item:
                sink.Add(item.Join, nameof(item.Join));
                return;
            case JoinSourcesTableFromNode item:
                sink.Add(item.First, nameof(item.First));
                sink.Add(item.Second, nameof(item.Second));
                sink.Add(item.Expression, nameof(item.Expression));
                sink.Add(item.TieBreak, nameof(item.TieBreak));
                return;
            case SchemaFromNode item:
                sink.Add(item.Parameters, nameof(item.Parameters));
                return;
            case UnpivotFromNode item:
                sink.Add(item.Source, nameof(item.Source));
                for (var i = 0; i < item.Entries.Count; i++)
                    sink.At(nameof(item.Entries), i)
                        .Add(item.Entries[i].Expression, nameof(UnpivotEntryNode.Expression));
                sink.AddRange(item.KeepFields, nameof(item.KeepFields));
                return;
            case ValuesFromNode item:
                for (var i = 0; i < item.Rows.Count; i++)
                {
                    var row = sink.At(nameof(item.Rows), i);
                    var fields = item.Rows[i].Fields;
                    for (var j = 0; j < fields.Count; j++)
                        row.At(nameof(ValuesRowNode.Fields), j)
                            .Add(fields[j].Expression, nameof(ValuesFieldNode.Expression));
                }
                return;
            default:
                VisitSchema(node);
                return;
        }
    }
}
