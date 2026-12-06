using System.Collections.Generic;
using System.Linq;
using Musoq.Parser.Helpers;

namespace Musoq.Parser.Nodes.From;

public class UnpivotFromNode : FromNode
{
    public const string DefaultAlias = "__unpivot";

    public UnpivotFromNode(
        FromNode source,
        string nameColumn,
        string valueColumn,
        IReadOnlyList<UnpivotEntryNode> entries,
        IReadOnlyList<FieldNode> keepFields
    )
        : this(source, nameColumn, valueColumn, entries, keepFields, null, DefaultAlias) { }

    public UnpivotFromNode(
        FromNode source,
        string nameColumn,
        string valueColumn,
        IReadOnlyList<UnpivotEntryNode> entries,
        IReadOnlyList<FieldNode> keepFields,
        Type returnType
    )
        : this(source, nameColumn, valueColumn, entries, keepFields, returnType, DefaultAlias) { }

    protected internal UnpivotFromNode(
        FromNode source,
        string nameColumn,
        string valueColumn,
        IReadOnlyList<UnpivotEntryNode> entries,
        IReadOnlyList<FieldNode> keepFields,
        Type? returnType,
        string alias
    )
        : base(alias, returnType)
    {
        Source = source ?? throw new ArgumentNullException(nameof(source));
        NameColumn = nameColumn ?? throw new ArgumentNullException(nameof(nameColumn));
        ValueColumn = valueColumn ?? throw new ArgumentNullException(nameof(valueColumn));
        Entries = entries ?? throw new ArgumentNullException(nameof(entries));
        KeepFields = keepFields ?? throw new ArgumentNullException(nameof(keepFields));
    }

    public FromNode Source { get; }

    public string NameColumn { get; }

    public string ValueColumn { get; }

    public IReadOnlyList<UnpivotEntryNode> Entries { get; }

    public IReadOnlyList<FieldNode> KeepFields { get; }

    public virtual UnpivotFromNode WithInputs(
        FromNode source,
        IReadOnlyList<UnpivotEntryNode> entries,
        IReadOnlyList<FieldNode> keepFields
    ) =>
        new(source, NameColumn, ValueColumn, entries, keepFields, ReturnType, Alias)
        {
            Span = Span,
            FullSpan = FullSpan,
        };

    public override string Id =>
        $"{nameof(UnpivotFromNode)}{Source.Id}{NameColumn}{ValueColumn}{string.Join(string.Empty, Entries.Select(entry => entry.Id))}{string.Join(string.Empty, KeepFields.Select(keepField => keepField.Id))}";

    public override void Accept(IExpressionVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        visitor.Visit(this);
    }

    public override string ToString()
    {
        var source = Source is ExpressionFromNode expression ? expression.Expression : Source;
        var nameColumn = SqlIdentifierText.Format(NameColumn);
        var valueColumn = SqlIdentifierText.Format(ValueColumn);
        var keep =
            KeepFields.Count == 0 ? string.Empty : $" keep {string.Join(", ", KeepFields.Select(RenderKeepField))}";
        return $"unpivot {source} on {nameColumn} in ({string.Join(", ", Entries)}) using {valueColumn}{keep}";
    }

    private static string RenderKeepField(FieldNode field) =>
        $"{NumericLiteralNode.FormatOperand(field.Expression)} as {SqlIdentifierText.FormatAlias(field.FieldName)}";
}
