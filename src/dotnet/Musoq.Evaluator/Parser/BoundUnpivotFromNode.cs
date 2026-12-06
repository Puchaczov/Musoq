using System.Collections.Generic;
using Musoq.Parser.Nodes;
using Musoq.Parser.Nodes.From;
using Musoq.Schema;

namespace Musoq.Evaluator.Parser;

internal sealed class BoundUnpivotFromNode(
    UnpivotFromNode definition,
    FromNode source,
    IReadOnlyList<UnpivotEntryNode> entries,
    IReadOnlyList<FieldNode> keepFields,
    IReadOnlyList<ISchemaColumn> columns
)
    : UnpivotFromNode(
        source,
        definition.NameColumn,
        definition.ValueColumn,
        entries,
        keepFields,
        typeof(object),
        definition.Alias
    )
{
    internal IReadOnlyList<ISchemaColumn> Columns { get; } = columns;

    public override UnpivotFromNode WithInputs(
        FromNode source,
        IReadOnlyList<UnpivotEntryNode> entries,
        IReadOnlyList<FieldNode> keepFields
    ) => new BoundUnpivotFromNode(this, source, entries, keepFields, Columns) { Span = Span, FullSpan = FullSpan };
}
