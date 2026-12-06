using System.Collections.Generic;
using System.Linq;
using Musoq.Evaluator.IR.Bindings;
using Musoq.Evaluator.IR.Expressions;

namespace Musoq.Evaluator.IR.Execution;

internal sealed partial class PhysicalLoweringImplementation
{
    private GeneratedRowShape CreateGeneratedShape(string typeName, ProjectedField[] fields)
    {
        var usedFieldNames = new HashSet<string>(StringComparer.Ordinal);

        return new GeneratedRowShape(
            typeName,
            fields
                .Select(field =>
                    new FieldBinding(
                        field.OutputName,
                        field.OutputName,
                        field.OutputIndex,
                        field.Expression.ReturnType,
                        FieldNullability.Unknown,
                        new GeneratedFieldAccess(
                            CreateGeneratedFieldName(field.OutputName, field.OutputIndex, usedFieldNames)
                        ),
                        sourceReadType: field.Expression.ReturnType,
                        enumType: field.Expression.EnumType
                    ) with
                    {
                        GeneratedTypeName = _shapeResolver.ScriptValues.ResolveGeneratedTypeName(field.Expression),
                    }
                )
                .ToArray()
        );
    }

    private GeneratedRowShape CreateGeneratedShape(
        string typeName,
        ProjectedField[] fields,
        IReadOnlyDictionary<string, RowShape> sourceLookup
    )
    {
        var usedFieldNames = new HashSet<string>(StringComparer.Ordinal);

        return new GeneratedRowShape(
            typeName,
            fields.Select(field => CreateProjectedFieldBinding(field, sourceLookup, usedFieldNames)).ToArray(),
            CreateContextBindings(sourceLookup)
        );
    }

    private FieldBinding CreateProjectedFieldBinding(
        ProjectedField field,
        IReadOnlyDictionary<string, RowShape> sourceLookup,
        HashSet<string> usedFieldNames
    )
    {
        var expression = ConvertProjectedExpression(field, sourceLookup);
        var columnType = ResolveProjectedFieldType(expression);
        var storageType = ResolveProjectedFieldStorageType(expression, columnType);

        var binding = new FieldBinding(
            field.OutputName,
            field.OutputName,
            field.OutputIndex,
            storageType,
            FieldNullability.Unknown,
            new GeneratedFieldAccess(CreateGeneratedFieldName(field.OutputName, field.OutputIndex, usedFieldNames)),
            storageType == columnType ? null : columnType,
            sourceReadType: CollectionStorageTypes.UsesCollectionInterface(columnType, storageType)
                ? storageType
                : columnType,
            enumType: field.Expression.EnumType
        )
        {
            InterpretationShape = expression.InterpretationShape,
        };

        var generatedTypeName =
            _shapeResolver.ScriptValues.ResolveGeneratedTypeName(field.Expression)
            ?? TryResolveGeneratedTypeName(expression, sourceLookup);
        return generatedTypeName is { } resolvedGeneratedTypeName
            ? binding with
            {
                GeneratedTypeName = resolvedGeneratedTypeName,
            }
            : binding;
    }

    private string? TryResolveGeneratedTypeName(
        ExecutionExpression expression,
        IReadOnlyDictionary<string, RowShape> sourceLookup
    )
    {
        if (
            ByteBufferViewShape.IsView(expression)
            || expression is ExecutionByteBufferOperation { Program.Result: ExecutionByteBufferResultKind.View }
        )
            return ByteBufferViewShape.TypeName;
        if (expression is ExecutionMethodCall { GeneratedResultTypeName: { } resultName })
            return resultName;
        if (expression is ExecutionStructuralRecord { GeneratedTypeName: { } nativeType })
            return nativeType;
        if (expression.InterpretationShape?.TypeName is { } interpretedType)
            return interpretedType;
        var returnType = expression.ReturnType.ResolveClrType();
        if (
            !GeneratedScalarGenericBinding.RequiresGeneratedSpecialization(returnType)
            && returnType != DynamicEntityBoundary.ExpandoType
            && !returnType.IsArray
        )
            return null;

        if (
            expression is not ExecutionFieldRead { Alias: { } alias, FieldName: { } fieldName }
            || !sourceLookup.TryGetValue(alias, out var sourceShape)
        )
        {
            return
                expression is ExecutionFieldRead { GeneratedTypeName: { Length: > 0 } generatedTypeName }
                && CanUseGeneratedTypeName(returnType)
                ? generatedTypeName
                : null;
        }

        if (expression is ExecutionFieldRead { AccessStrategy: GeneratedRowNestedAccess nested })
        {
            var root = sourceShape.Fields.FirstOrDefault(field =>
                field.AccessStrategy is GeneratedFieldAccess access && access.FieldName == nested.FieldName
                || field.Name == nested.FieldName
            );
            if (
                root?.GeneratedTypeName is { } rootTypeName
                && _shapeResolver.ScriptValues.ResolveMemberStorageTypeName(rootTypeName, nested.PropertyPath)
                    is { } memberTypeName
            )
                return memberTypeName;
        }

        if (expression is ExecutionFieldRead { GeneratedTypeName: { Length: > 0 } expressionGeneratedTypeName })
            return CanUseGeneratedTypeName(returnType) ? expressionGeneratedTypeName : null;

        var sourceRelativeName = fieldName.StartsWith($"{alias}.", StringComparison.OrdinalIgnoreCase)
            ? fieldName[(alias.Length + 1)..]
            : fieldName;

        var resolvedGeneratedTypeName = sourceShape
            .Fields.FirstOrDefault(field =>
                string.Equals(field.Name, fieldName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(field.Name, sourceRelativeName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(
                    field.QualifiedName,
                    $"{alias}.{sourceRelativeName}",
                    StringComparison.OrdinalIgnoreCase
                )
            )
            ?.GeneratedTypeName;

        return resolvedGeneratedTypeName is not null && CanUseGeneratedTypeName(returnType)
            ? resolvedGeneratedTypeName
            : null;
    }

    private static bool CanUseGeneratedTypeName(Type returnType) =>
        GeneratedScalarGenericBinding.RequiresGeneratedSpecialization(returnType)
        || returnType == DynamicEntityBoundary.ExpandoType;

    private static Type ResolveProjectedFieldType(ExecutionExpression expression)
    {
        var type = expression.ReturnType.ResolveClrType();
        return ShouldLiftNullableProjection(expression) ? typeof(Nullable<>).MakeGenericType(type) : type;
    }

    private static Type ResolveProjectedFieldStorageType(ExecutionExpression expression, Type columnType)
    {
        if (expression is ExecutionBinary binary && IsNullableTemporalSubtraction(binary))
            return typeof(TimeSpan?);

        var sourceType = CollectionStorageTypes.ReadType(expression).ResolveClrType();
        return CollectionStorageTypes.UsesCollectionInterface(columnType, sourceType) ? sourceType : columnType;
    }

    private static bool ShouldLiftNullableProjection(ExecutionExpression expression)
    {
        return expression is ExecutionBinary binary
            && CanLiftNullableTransitionBinary(binary.Kind)
            && binary.ReturnType.ResolveClrType().IsValueType
            && Nullable.GetUnderlyingType(binary.ReturnType.ResolveClrType()) == null
            && !IsNullableTemporalSubtraction(binary)
            && (ContainsNullablePositionalFieldRead(binary) || ContainsLiftedNullableArithmeticInput(binary));
    }

    private static bool CanLiftNullableTransitionBinary(BinaryOpKind kind)
    {
        return kind
            is BinaryOpKind.Add
                or BinaryOpKind.Subtract
                or BinaryOpKind.Multiply
                or BinaryOpKind.Divide
                or BinaryOpKind.Modulo
                or BinaryOpKind.BitwiseAnd
                or BinaryOpKind.BitwiseOr
                or BinaryOpKind.BitwiseXor
                or BinaryOpKind.LeftShift
                or BinaryOpKind.RightShift;
    }

    private static bool IsNullableTemporalSubtraction(ExecutionBinary binary)
    {
        return binary.Kind == BinaryOpKind.Subtract
            && binary.ReturnType.ResolveClrType() == typeof(TimeSpan)
            && IsNullableTemporal(binary.Left.ReturnType.ResolveClrType())
            && IsNullableTemporal(binary.Right.ReturnType.ResolveClrType());
    }

    private static bool IsNullableTemporal(Type type)
    {
        var underlyingType = Nullable.GetUnderlyingType(type);
        return underlyingType == typeof(DateTime) || underlyingType == typeof(DateTimeOffset);
    }

    private static bool ContainsLiftedNullableArithmeticInput(ExecutionBinary binary)
    {
        return ContainsLiftedNullableArithmeticInput(binary.Left)
            || ContainsLiftedNullableArithmeticInput(binary.Right);
    }

    private static bool ContainsLiftedNullableArithmeticInput(ExecutionExpression expression)
    {
        return expression switch
        {
            ExecutionFieldRead fieldRead => Nullable.GetUnderlyingType(fieldRead.ReturnType.ResolveClrType()) != null,
            ExecutionBinary binary when CanLiftNullableTransitionBinary(binary.Kind) =>
                ContainsLiftedNullableArithmeticInput(binary),
            ExecutionUnary unary => ContainsLiftedNullableArithmeticInput(unary.Operand),
            ExecutionStrictCast strictCast => ContainsLiftedNullableArithmeticInput(strictCast.Expression),
            _ => false,
        };
    }

    private static bool ContainsNullablePositionalFieldRead(ExecutionExpression expression)
    {
        return expression switch
        {
            ExecutionFieldRead fieldRead => fieldRead.AccessStrategy is PositionalAccess
                && Nullable.GetUnderlyingType(fieldRead.ReturnType.ResolveClrType()) != null,
            ExecutionBinary binary => ContainsNullablePositionalFieldRead(binary.Left)
                || ContainsNullablePositionalFieldRead(binary.Right),
            ExecutionUnary unary => ContainsNullablePositionalFieldRead(unary.Operand),
            ExecutionMethodCall method => method.Arguments.Any(ContainsNullablePositionalFieldRead)
                || (method.InjectedSource != null && ContainsNullablePositionalFieldRead(method.InjectedSource)),
            ExecutionStrictCast strictCast => ContainsNullablePositionalFieldRead(strictCast.Expression),
            ExecutionIsNullCheck isNull => ContainsNullablePositionalFieldRead(isNull.Expression),
            ExecutionInCheck inCheck => ContainsNullablePositionalFieldRead(inCheck.Expression)
                || inCheck.Values.Any(ContainsNullablePositionalFieldRead),
            ExecutionPatternMatch
            or ExecutionStringMatch
            or ExecutionPrepareLikeMatcher
            or ExecutionPreparedLikeMatch
            or ExecutionDynamicLikeMatch
            or ExecutionLikeMatcherCacheSlot
            or ExecutionPrepareRLikeMatcher
            or ExecutionPreparedRLikeMatch
            or ExecutionDynamicRLikeMatch
            or ExecutionRLikeMatcherCacheSlot => PatternExpressionFacts.AnyChild(
                expression,
                ContainsNullablePositionalFieldRead
            ),
            ExecutionBetween between => ContainsNullablePositionalFieldRead(between.Expression)
                || ContainsNullablePositionalFieldRead(between.Low)
                || ContainsNullablePositionalFieldRead(between.High),
            ExecutionCaseWhen caseWhen => caseWhen.Branches.Any(branch =>
                ContainsNullablePositionalFieldRead(branch.Condition)
                || ContainsNullablePositionalFieldRead(branch.Result)
            ) || (caseWhen.ElseExpression != null && ContainsNullablePositionalFieldRead(caseWhen.ElseExpression)),
            ExecutionStringConcatenation concatenation => concatenation.Expressions.Any(
                ContainsNullablePositionalFieldRead
            ),
            ExecutionCoalesce coalesce => coalesce.Expressions.Any(ContainsNullablePositionalFieldRead),

            ExecutionValueTupleKey valueTupleKey => valueTupleKey.Parts.Any(ContainsNullablePositionalFieldRead),
            ExecutionAggregateCall aggregateCall => aggregateCall.Arguments.Any(ContainsNullablePositionalFieldRead),
            _ => false,
        };
    }
}
