using System.Linq;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Parser;
using Musoq.Parser.Nodes;
using Musoq.Schema;
using Musoq.Schema.DataSources;
using Musoq.Schema.StructuralInputs;

namespace Musoq.Evaluator;

internal sealed class StructuralProjectionColumn(string name, int index, StructuralTypeDescriptor shape)
    : SchemaColumn(name, index, shape.CoreValueType)
{
    internal StructuralTypeDescriptor Shape { get; } = shape;
}

internal static class StructuralProjectionColumns
{
    internal static AccessColumnNode CreateAccess(
        ISchemaColumn column,
        string alias,
        TextSpan span,
        int? sourceIndex = null
    ) =>
        column is StructuralProjectionColumn structural
            ? new StructuralAccessColumnNode(column.ColumnName, alias, structural.Shape, span)
            {
                SourceColumnIndex = sourceIndex,
            }
            : new AccessColumnNode(column.ColumnName, alias, column.ColumnType, span, column.IntendedTypeName)
            {
                SourceColumnIndex = sourceIndex,
            };

    internal static ISchemaColumn Rename(ISchemaColumn column, string name)
    {
        ISchemaColumn renamed = column is StructuralProjectionColumn structural
            ? new StructuralProjectionColumn(name, column.ColumnIndex, structural.Shape)
            : new SchemaColumn(
                name,
                column.ColumnIndex,
                column.ColumnType,
                column.SourceReadType,
                column.EnumType,
                column.IntendedTypeName,
                column.ReadModifiers,
                column.Stability
            );
        return InterpretationColumn.Copy(renamed, column);
    }

    internal static StructuralTypeDescriptor? Describe(Node node) =>
        node switch
        {
            RecordLiteralNode record => StructuralTypeDescriptor.Record(
                typeof(StructuralValue),
                record.Fields.Select(field => new StructuralFieldDescriptor(
                    field.Name,
                    DescribeValue(field.Expression),
                    true
                ))
            ),
            StructuralAccessColumnNode column => column.Shape,
            DotNode { Expression: StructuralPropertyValueNode property } => property.Shape,
            _ => null,
        };

    private static StructuralTypeDescriptor DescribeValue(Node node)
    {
        if (Describe(node) is { } record)
            return record;
        if (node is ArrayLiteralNode array)
        {
            var expression = (StructuralArrayLiteral)new ExpressionConverter().Convert(array);
            var exemplar = array.Elements.FirstOrDefault(element => element is not NullNode);
            var element =
                exemplar is RecordLiteralNode or ArrayLiteralNode ? DescribeValue(exemplar)
                : exemplar is not null && Describe(exemplar) is { } shape ? shape
                : DescribeScalar(expression.ElementType);
            return StructuralTypeDescriptor.Collection(expression.ReturnType, element);
        }
        var type =
            node.ReturnType is NullNode.NullType
                ? typeof(DBNull)
                : node.ReturnType
                    ?? throw new InvalidOperationException("A structural field requires an inferred type.");
        return DescribeScalar(type);
    }

    private static StructuralTypeDescriptor DescribeScalar(Type type) =>
        StructuralTypeDescriptor.Scalar(
            Nullable.GetUnderlyingType(type) ?? type,
            !type.IsValueType || Nullable.GetUnderlyingType(type) is not null
        );
}
