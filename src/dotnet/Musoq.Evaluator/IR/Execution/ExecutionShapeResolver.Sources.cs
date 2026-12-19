using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.IR.Bindings;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Physical.Nodes;
using Musoq.Evaluator.IR.Planning;
using Musoq.Plugins;

namespace Musoq.Evaluator.IR.Execution;

public sealed partial class ExecutionShapeResolver
{
    public RowShape ResolveSourceShape(PhysicalSchemaScanNode scan)
    {
        ArgumentNullException.ThrowIfNull(scan);

        if (
            scan.SourceTransferStrategy is
            { Mode: SourceTransferMode.QueryScopedRows, Carrier: not null, Shape: not null } transfer
        )
        {
            return QueryRowSourceShapeFactory.Create(scan.Alias, transfer);
        }

        var entityType = scan.BoundTable?.EntityType ?? ResolveEntityType(scan.Alias);
        var columns = ResolveColumns(scan);
        var scalarShape = IsScalar(entityType)
            ? CreateDirectScalarSourceShapeOrNull(scan.Alias, entityType, columns)
            : null;
        if (scalarShape != null)
            return scalarShape;

        if (DynamicEntityBoundary.IsNameIndexedSource(entityType))
            throw new Musoq.Evaluator.Exceptions.SourcePlanContractException(
                $"Source '{scan.Alias}' requires native query-scoped rows; erased dictionary transfer is unsupported.",
                Musoq.Abstractions.TextSpan.Empty
            );

        if (!CanUseSourceEntityShape(entityType))
            return CreateReflectedSourceShape(scan.Alias, entityType, columns);

        var fields = CreateFieldBindings(scan.Alias, columns, column => ResolveAccessStrategy(entityType, column));
        return new SourceEntityShape(scan.Alias, entityType, fields);
    }

    public RowShape ResolveInterpretSourceShape(PhysicalInterpretSourceNode interpret)
    {
        ArgumentNullException.ThrowIfNull(interpret);
        var entityType = ResolveInterpretEntityType(interpret);
        var columns = ResolveInterpretColumns(interpret);
        if (interpret.FieldReader is { } reader)
            columns = columns
                .Select(column =>
                    reader.Demand(column.Name) == InterpretationFieldDemand.Length
                        ? column with
                        {
                            Type = typeof(int?),
                            SourceReadType = typeof(int?),
                            IntendedTypeName = null,
                        }
                        : column
                )
                .ToArray();
        if (HasGeneratedInterpreterTypeName(interpret.SchemaName))
        {
            _schemaRegistry!.TryGetSchema(interpret.SchemaName, out var registration);
            var shape = CreateClrMemberSourceShape(
                interpret.Alias,
                columns,
                interpret.Kind is InterpretSourceKind.PartialInterpret or InterpretSourceKind.PartialParse
                    ? $"Musoq.Schema.Interpreters.PartialInterpretResult<{registration?.GeneratedTypeName}>"
                    : interpret.FieldReader?.TypeName ?? registration?.GeneratedTypeName,
                column =>
                    column == "ParsedFields"
                    && interpret.Kind is InterpretSourceKind.PartialInterpret or InterpretSourceKind.PartialParse
                        ? registration?.GeneratedTypeName
                        : InterpretationPropertyTypeNameResolver.ResolvePropertyTypeName(
                            interpret.SchemaName,
                            column,
                            _schemaRegistry
                        )
            );
            var result =
                registration?.Node is Musoq.Parser.Nodes.InterpretationSchema.TextSchemaNode
                    ? new TextResultShapeBinding(_schemaRegistry).Schema(interpret.SchemaName)
                    : _schemaRegistry.EmbeddedTextShapes?.Record(
                        BinarySchemaGenericResolver.ParseReference(interpret.SchemaName)
                    );
            if (result == null)
                return shape;
            var partial = interpret.Kind is InterpretSourceKind.PartialInterpret or InterpretSourceKind.PartialParse;
            return shape with
            {
                Fields = shape
                    .Fields.Select(field =>
                    {
                        var value = partial && field.Name == "ParsedFields" ? result : result.Member(field.Name);
                        return value == null
                            ? field
                            : field with
                            {
                                InterpretationShape = new ExecutionInterpretationShape(value),
                                GeneratedTypeName = value.TypeName,
                            };
                    })
                    .ToArray(),
            };
        }

        return CreateSourceShape(interpret.Alias, entityType, columns);
    }

    public RowShape ResolvePropertySourceShape(PhysicalPropertySourceNode property)
    {
        ArgumentNullException.ThrowIfNull(property);
        if (InterpretationPropertyTypeNameResolver.HasGeneratedEnumerableElementType(property, _schemaRegistry))
        {
            var generatedTypeName = InterpretationPropertyTypeNameResolver.ResolveEnumerableTypeName(
                property,
                _schemaRegistry
            );
            if (generatedTypeName?.EndsWith("[]", StringComparison.Ordinal) == true)
                generatedTypeName = generatedTypeName[..^2];

            if (
                generatedTypeName is not null
                && _schemaRegistry is not null
                && TextSwitchPropertyResolver.Find(_schemaRegistry, generatedTypeName) is { } element
            )
            {
                var source = CreateClrMemberSourceShape(
                    property.Alias,
                    property.OutputSchema.Columns,
                    element.TypeName
                );
                var shape = new ExecutionInterpretationShape(element);
                return source with
                {
                    ElementInterpretationShape = shape,
                    Fields = source
                        .Fields.Select(field =>
                        {
                            var member = shape.Member(field.Name);
                            return field with { InterpretationShape = member, GeneratedTypeName = member?.TypeName };
                        })
                        .ToArray(),
                };
            }
            return CreateClrMemberSourceShape(
                property.Alias,
                property.OutputSchema.Columns,
                generatedTypeName,
                column =>
                    InterpretationPropertyTypeNameResolver.ResolvePropertyTypeNameFromGeneratedType(
                        generatedTypeName!,
                        column,
                        _schemaRegistry
                    )
            );
        }

        return ResolveEnumerableSourceShape(property.Alias, property.ResultType, property.OutputSchema.Columns);
    }

    public RowShape ResolveAccessMethodSourceShape(PhysicalAccessMethodSourceNode accessMethod)
    {
        ArgumentNullException.ThrowIfNull(accessMethod);
        if (accessMethod.MethodCallExpression is SubqueryExpression { Kind: SubqueryResultKind.Rows })
            return TableRowShape.FromSchema(accessMethod.Alias, accessMethod.OutputSchema);
        return ResolveEnumerableSourceShape(
            accessMethod.Alias,
            accessMethod.ResultType,
            accessMethod.OutputSchema.Columns
        );
    }

    private static RowShape ResolveEnumerableSourceShape(
        string alias,
        Type resultType,
        IReadOnlyList<ColumnSchema> columns
    )
    {
        var elementType = ResolveEnumerableElementType(resultType);
        if (IsScalar(elementType))
            return CreateEnumerableScalarSourceShape(alias, elementType, columns)
                ?? CreateSourceShape(alias, typeof(PrimitiveTypeEntity<>).MakeGenericType(elementType), columns);

        return CreateSourceShape(alias, elementType, columns) with
        {
            IsRecordEnumerable = true,
        };
    }

    private static SourceEntityShape? CreateEnumerableScalarSourceShape(
        string alias,
        Type elementType,
        IReadOnlyList<ColumnSchema> columns
    )
    {
        var resolvedColumns = ResolveColumns(elementType, columns);
        if (
            !CanUseSourceEntityShape(elementType)
            || !resolvedColumns.Any(static column => column.ColumnName == nameof(PrimitiveTypeEntity<int>.Value))
            || resolvedColumns.Any(static column => column.ColumnName is not ("Value" or "Ordinal"))
        )
            return null;

        var fields = CreateFieldBindings(
            alias,
            resolvedColumns,
            static column =>
                column.ColumnName == nameof(PrimitiveTypeEntity<int>.Value)
                    ? new DirectScalarValueAccess()
                    : new ClrPropertyAccess(column.ColumnName)
        );
        return new SourceEntityShape(alias, elementType, fields);
    }
}
