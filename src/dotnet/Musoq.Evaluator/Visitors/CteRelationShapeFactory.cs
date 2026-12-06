using System.Collections.Generic;
using Musoq.Schema;
using Musoq.Schema.StructuralInputs;

namespace Musoq.Evaluator.Visitors;

/// <summary>Builds the structural output shape exposed by a CTE relation.</summary>
internal static class CteRelationShapeFactory
{
    public static CteRelationShape CreateRecordShape(IReadOnlyList<ISchemaColumn> columns)
    {
        ArgumentNullException.ThrowIfNull(columns);

        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var fields = new StructuralFieldDescriptor[columns.Count];
        for (var index = 0; index < columns.Count; index++)
        {
            var column = columns[index];
            if (!names.Add(column.ColumnName))
                return new CteRelationShape(null, column.ColumnName);

            fields[index] = new StructuralFieldDescriptor(
                column.ColumnName,
                StructuralTypeDescriptor.FromClrType(column.ColumnType),
                required: true
            );
        }

        return new CteRelationShape(StructuralTypeDescriptor.Record(typeof(StructuralValue), fields), null);
    }
}

internal readonly record struct CteRelationShape(StructuralTypeDescriptor? Record, string? DuplicateColumnName);
