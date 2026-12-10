using System.Collections.Generic;
using System.Globalization;
using Musoq.Evaluator.IR.Bindings;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Logical.Nodes;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.Nodes;

namespace Musoq.Evaluator.IR.Execution;

internal sealed partial class PhysicalLoweringImplementation
{
    private LoweringAttempt<ProjectedField[]> CreateNestedSourceProjectionFields(
        PhysicalNode source,
        IReadOnlyDictionary<string, int> cteIndexes,
        IReadOnlyDictionary<string, GeneratedRowShape>? cteShapesByName
    )
    {
        var fields = new List<ProjectedField>();
        var collection = CollectNestedSourceProjectionFields(source, cteIndexes, cteShapesByName, fields);
        if (!collection.IsBuilt)
            return LoweringAttempt<ProjectedField[]>.Unsupported(collection.UnsupportedReason);

        return LoweringAttempt<ProjectedField[]>.Built(fields.ToArray());
    }

    private ProjectionFieldCollectionResult CollectNestedSourceProjectionFields(
        PhysicalNode source,
        IReadOnlyDictionary<string, int> cteIndexes,
        IReadOnlyDictionary<string, GeneratedRowShape>? cteShapesByName,
        List<ProjectedField> fields,
        bool withOrdinality = false,
        bool nullExtended = false
    )
    {
        if (source is PhysicalNestedLoopApplyNode apply)
        {
            var left = CollectNestedSourceProjectionFields(
                apply.Left,
                cteIndexes,
                cteShapesByName,
                fields,
                nullExtended: nullExtended
            );
            if (!left.IsBuilt)
                return left;

            return CollectNestedSourceProjectionFields(
                apply.Right,
                cteIndexes,
                cteShapesByName,
                fields,
                withOrdinality: apply.WithOrdinality,
                nullExtended: nullExtended || apply.Kind == ApplyKind.Outer
            );
        }

        if (source is PhysicalNestedLoopJoinNode nestedLoopJoin)
            return CollectNestedJoinProjectionFields(
                nestedLoopJoin.Left,
                nestedLoopJoin.Right,
                nestedLoopJoin.Kind,
                nestedLoopJoin.WithOrdinality
            );

        if (source is PhysicalHashJoinNode hashJoin)
            return CollectNestedJoinProjectionFields(hashJoin.Left, hashJoin.Right, hashJoin.Kind);

        if (source is PhysicalSortMergeJoinNode sortMergeJoin)
            return CollectNestedJoinProjectionFields(sortMergeJoin.Left, sortMergeJoin.Right, sortMergeJoin.Kind);

        if (source is PhysicalInterpretSourceNode interpret)
        {
            var interpretSource = ValidateInterpretSource(interpret);
            if (!interpretSource.IsBuilt)
                return ProjectionFieldCollectionResult.Unsupported(interpretSource.UnsupportedReason);
        }

        var shape = ResolveSourceShape(source, cteIndexes, cteShapesByName);
        if (shape == null)
        {
            return ProjectionFieldCollectionResult.Unsupported(
                $"Execution IR apply lowering cannot resolve nested apply source shape for {source.GetType().Name}."
            );
        }

        if (withOrdinality)
        {
            var alias = RowShapeLookup.ResolveSourceAlias(shape);
            var ordinal = new ExecutionVariable(CreateApplyOrdinalityVariableName(alias), typeof(int));
            shape = AddApplyOrdinalityAccess(shape, ordinal);
        }

        foreach (var field in shape.Fields)
        {
            fields.Add(
                new ProjectedField(
                    CreateMaterializedSourceProjectionFieldName(field),
                    CreateMaterializedSourceProjectionColumnRef(field, nullExtended),
                    fields.Count
                )
            );
        }

        return ProjectionFieldCollectionResult.Success();

        ProjectionFieldCollectionResult CollectNestedJoinProjectionFields(
            PhysicalNode left,
            PhysicalNode right,
            JoinKind kind,
            bool rightWithOrdinality = false
        )
        {
            var leftFields = CollectNestedSourceProjectionFields(
                left,
                cteIndexes,
                cteShapesByName,
                fields,
                nullExtended: nullExtended || kind is JoinKind.RightOuter or JoinKind.FullOuter
            );
            if (!leftFields.IsBuilt || JoinKindSemantics.ProducesLeftOnly(kind))
                return leftFields;

            return CollectNestedSourceProjectionFields(
                right,
                cteIndexes,
                cteShapesByName,
                fields,
                rightWithOrdinality,
                nullExtended || kind is JoinKind.LeftOuter or JoinKind.FullOuter or JoinKind.AsofLeft
            );
        }
    }

    private static string CreateMaterializedSourceProjectionFieldName(FieldBinding field)
    {
        return string.IsNullOrWhiteSpace(field.QualifiedName) ? field.Name : field.QualifiedName;
    }

    private static ColumnRef CreateMaterializedSourceProjectionColumnRef(FieldBinding field, bool nullExtended)
    {
        var qualifiedName = CreateMaterializedSourceProjectionFieldName(field);
        var separatorIndex = qualifiedName.IndexOf('.', StringComparison.Ordinal);
        var type = field.Type.ResolveClrType();
        if (nullExtended)
            type = LiftNullExtendedProjectionType(type);

        return separatorIndex > 0
            ? new ColumnRef(
                qualifiedName[..separatorIndex],
                qualifiedName[(separatorIndex + 1)..],
                type,
                field.GeneratedTypeName
            )
            {
                Stability = field.Stability,
            }
            : new ColumnRef(string.Empty, qualifiedName, type, field.GeneratedTypeName) { Stability = field.Stability };
    }

    private static string CreateNestedJoinSourceAlias(PhysicalNode join, int schemaFromIndex)
    {
        return CreateIdentifierCandidate(
            $"join_{schemaFromIndex.ToString(CultureInfo.InvariantCulture)}_{CreateMaterializedSourceAliasFragment(join)}",
            schemaFromIndex
        );
    }

    private static string CreateNestedApplySourceAlias(PhysicalNestedLoopApplyNode apply, int schemaFromIndex)
    {
        return CreateIdentifierCandidate(
            $"apply_{schemaFromIndex.ToString(CultureInfo.InvariantCulture)}_{CreateMaterializedSourceAliasFragment(apply)}",
            schemaFromIndex
        );
    }

    private static string CreateNestedSourceShapeName(string sourceAlias)
    {
        return CreateIdentifierCandidate($"{sourceAlias}Row0", 0);
    }

    private static string CreateMaterializedSourceAliasFragment(PhysicalNode source)
    {
        return source switch
        {
            PhysicalSchemaScanNode scan => scan.Alias,
            PhysicalCteRefNode cteRef => cteRef.Alias,
            PhysicalInterpretSourceNode interpret => interpret.Alias,
            PhysicalPropertySourceNode property => property.Alias,
            PhysicalAccessMethodSourceNode accessMethod => accessMethod.Alias,
            PhysicalValuesScanNode values => values.Alias,
            PhysicalNestedLoopApplyNode apply =>
                $"{CreateMaterializedSourceAliasFragment(apply.Left)}_{CreateMaterializedSourceAliasFragment(apply.Right)}",
            PhysicalNestedLoopJoinNode join =>
                $"{CreateMaterializedSourceAliasFragment(join.Left)}_{CreateMaterializedSourceAliasFragment(join.Right)}",
            PhysicalHashJoinNode join =>
                $"{CreateMaterializedSourceAliasFragment(join.Left)}_{CreateMaterializedSourceAliasFragment(join.Right)}",
            PhysicalSortMergeJoinNode join =>
                $"{CreateMaterializedSourceAliasFragment(join.Left)}_{CreateMaterializedSourceAliasFragment(join.Right)}",
            _ => source.GetType().Name,
        };
    }
}
