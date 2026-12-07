using System.Linq;
using Musoq.Evaluator.Exceptions;
using Musoq.Evaluator.Resources;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Nodes;
using Musoq.Schema;
using static Musoq.Evaluator.Visitors.BuildMetadataAndInferTypesVisitorUtilities;

namespace Musoq.Evaluator.Visitors;

public partial class BuildMetadataAndInferTypesVisitor
{
    private void MakeSureBothSideFieldsAreOfAssignableTypes(
        QueryNode left,
        QueryNode right,
        string cachedSetOperatorKey
    )
    {
        var leftFields = left.Select.Fields;
        var rightFields = right.Select.Fields;

        ValidateSelectFieldsArePrimitive(leftFields, "SET operator (left side)");
        ValidateSelectFieldsArePrimitive(rightFields, "SET operator (right side)");

        if (leftFields.Length != rightFields.Length)
        {
            if (TryReportSetOperatorColumnCount(right))
                return;
            throw new SetOperatorMustHaveSameQuantityOfColumnsException();
        }

        ReconcileFieldTypesForSetOperation(leftFields, rightFields);

        _queryState.CachedSetFields.TryAdd(cachedSetOperatorKey, [.. leftFields]);
    }

    private void MakeSureBothSideFieldsAreOfAssignableTypes(
        QueryNode left,
        string cachedSetOperatorKey,
        string currentSetOperatorKey
    )
    {
        var leftFields = left.Select.Fields;
        var rightFields = _queryState.CachedSetFields[cachedSetOperatorKey];

        ValidateSelectFieldsArePrimitive(leftFields, "SET operator");

        if (leftFields.Length != rightFields.Length)
        {
            if (TryReportSetOperatorColumnCount(left))
                return;
            throw new SetOperatorMustHaveSameQuantityOfColumnsException();
        }

        ReconcileFieldTypesForSetOperation(leftFields, rightFields);

        _queryState.CachedSetFields.TryAdd(currentSetOperatorKey, [.. leftFields]);
    }

    private void ReconcileFieldTypesForSetOperation(FieldNode[] leftFields, FieldNode[] rightFields)
    {
        for (var i = 0; i < leftFields.Length; i++)
        {
            if (
                DiagnosticRecovery.HasErrorsWithin(DiagnosticContext, leftFields[i].Expression)
                || DiagnosticRecovery.HasErrorsWithin(DiagnosticContext, rightFields[i].Expression)
            )
                continue;

            var leftType = leftFields[i].Expression.ReturnType ?? typeof(object);
            var rightType = rightFields[i].Expression.ReturnType ?? typeof(object);
            var leftHasEnum = TryGetEnumExpressionType(leftFields[i].Expression, out var leftEnum);
            var rightHasEnum = TryGetEnumExpressionType(rightFields[i].Expression, out var rightEnum);

            if (leftHasEnum || rightHasEnum)
            {
                if (leftHasEnum && rightHasEnum)
                {
                    if (!leftEnum.Equals(rightEnum))
                    {
                        ReportEnumIdentityMismatch(leftEnum, rightEnum, rightFields[i]);
                        continue;
                    }

                    if (IsNullableValueType(leftType) || IsNullableValueType(rightType))
                    {
                        leftFields[i] = PromoteEnumFieldToNullable(leftFields[i], leftEnum);
                        rightFields[i] = PromoteEnumFieldToNullable(rightFields[i], rightEnum);
                    }
                }
                else
                {
                    var enumType = leftHasEnum ? leftEnum : rightEnum;
                    var ordinaryField = leftHasEnum ? rightFields[i] : leftFields[i];
                    if (ordinaryField.Expression is NullNode)
                    {
                        var enumField = leftHasEnum ? leftFields[i] : rightFields[i];
                        var contextualNull = new NullNode(
                            MakeNullableEnumCarrierType(enumField.Expression.ReturnType, enumType),
                            ordinaryField.Expression.Span
                        );
                        MarkEnumExpression(contextualNull, enumType);
                        var replacement = new FieldNode(
                            contextualNull,
                            ordinaryField.FieldOrder,
                            ordinaryField.FieldName,
                            ordinaryField.Span
                        );
                        if (leftHasEnum)
                            rightFields[i] = replacement;
                        else
                            leftFields[i] = replacement;

                        if (leftHasEnum)
                            leftFields[i] = PromoteEnumFieldToNullable(leftFields[i], enumType);
                        else
                            rightFields[i] = PromoteEnumFieldToNullable(rightFields[i], enumType);
                    }
                    else
                    {
                        ReportEnumSemanticError(
                            DiagnosticCode.MQ3110_UnsupportedEnumOperator,
                            $"SET operands cannot combine enum type '{enumType.DisplayName}' with an ordinary '{ordinaryField.Expression.ReturnType?.Name ?? "unknown"}' value.",
                            ordinaryField
                        );
                        continue;
                    }
                }

                leftType = leftFields[i].Expression.ReturnType ?? typeof(object);
                rightType = rightFields[i].Expression.ReturnType ?? typeof(object);
                if (
                    leftType == rightType
                    || leftFields[i].Expression is NullNode
                    || rightFields[i].Expression is NullNode
                )
                    continue;
            }

            if (
                leftType != rightType
                && !TryReconcileNullSetFields(ref leftFields[i], ref rightFields[i])
                && !TryReconcileNullableSetFields(ref leftFields[i], ref rightFields[i])
            )
            {
                if (TryReportSetOperatorColumnTypes(leftFields[i], rightFields[i], rightFields[i]))
                    continue;
                throw new SetOperatorMustHaveSameTypesOfColumnsException(leftFields[i], rightFields[i]);
            }

            MergeSetInterpretationShape(leftFields[i].Expression, rightFields[i].Expression);
        }
    }

    /// <summary>
    ///     Reports or throws an unknown column exception. If diagnostic context is available,
    ///     reports the error and returns true (to allow continuation). Otherwise throws.
    /// </summary>
    /// <param name="identifier">The column identifier that was not found.</param>
    /// <param name="columns">Available columns for suggestions.</param>
    /// <param name="node">The node where the error occurred.</param>
    /// <returns>True if error was reported (continue execution), false if thrown.</returns>
    protected bool TryReportOrThrowUnknownColumn(string identifier, ISchemaColumn[] columns, Node node)
    {
        return TryReportOrThrowUnknownColumn(identifier, columns, node, null);
    }

    private bool TryReportOrThrowUnknownColumn(
        string identifier,
        ISchemaColumn[] columns,
        Node node,
        ISchemaTable? diagnosticTable
    )
    {
        ArgumentNullException.ThrowIfNull(node);
        if (DiagnosticContext != null)
        {
            var dialectMessage = GetDialectColumnHint(identifier);
            if (dialectMessage != null)
            {
                DiagnosticContext.ReportError(DiagnosticCode.MQ3001_UnknownColumn, dialectMessage, node);
                return true;
            }

            var availableColumns = columns.Select(c => c.ColumnName);
            if (diagnosticTable is IColumnDiagnosticMetadata metadata)
                availableColumns = availableColumns.Concat(
                    metadata
                        .GetDiagnosticColumnNames()
                        .Where(name => !string.Equals(name, identifier, StringComparison.Ordinal))
                );
            DiagnosticContext.ReportUnknownColumn(identifier, availableColumns, node);
            return true;
        }

        var span = node.SpanOrEmpty();
        PrepareAndThrowUnknownColumnExceptionMessage(identifier, columns, span);
        return false;
    }

    /// <summary>
    ///     Reports an unknown alias error if diagnostic context is available.
    /// </summary>
    /// <param name="alias">The alias that was not found.</param>
    /// <param name="availableAliases">Available aliases for suggestions.</param>
    /// <param name="node">The node where the error occurred.</param>
    /// <returns>True if error was reported (continue execution), false otherwise.</returns>
    protected bool TryReportUnknownAlias(string alias, string[] availableAliases, Node node)
    {
        if (DiagnosticContext != null)
        {
            DiagnosticContext.ReportUnknownAlias(alias, availableAliases, node);
            return true;
        }

        throw new UnknownAliasException(alias, node.SpanOrEmpty(), GetVisibleAliases());
    }

    internal QueryNode GetBoundSetOperand() =>
        PeekSemanticNode() as QueryNode ?? throw new InvalidOperationException("Expected a bound left set operand.");

    internal void VisitSetOperationNode(SetOperatorNode node, string setOperatorName, QueryNode? chainOutput = null)
    {
        var right = PopSemanticNode();
        var left = PopSemanticNode();

        if (left is not QueryNode leftQuery)
            throw new InvalidOperationException($"Expected left side of {setOperatorName} to be a query node.");

        var keyProjection = chainOutput ?? leftQuery;
        var keys = node.Keys;
        if (node.Keys.Length > 0 && _activeRecursiveCteName != null)
        {
            if (!TryCanonicalizeRecursiveSetOperatorKeys(leftQuery, node.Keys, node, out keys))
            {
                PushSemanticNode(left);
                PushSemanticNode(right);
                PushSemanticNode(CreateSetOperatorNode(setOperatorName, node, keys, left, right));
                return;
            }
        }
        else if (node.Keys.Length > 0 && !ValidateSetOperatorKeys(keyProjection, node.Keys, node))
        {
            PushSemanticNode(left);
            PushSemanticNode(right);
            PushSemanticNode(CreateSetOperatorNode(setOperatorName, node, keys, left, right));
            return;
        }

        var key = CreateSetOperatorPositionKey();
        _sourceBinding.CurrentScope[MetaAttributes.SetOperatorName] = key;

        if (right is QueryNode rightAsQueryNode)
        {
            if (_activeRecursiveCteName is { } recursiveCteName)
                ValidateRecursiveCteOutput(leftQuery, rightAsQueryNode, key, recursiveCteName);
            else
                MakeSureBothSideFieldsAreOfAssignableTypes(leftQuery, rightAsQueryNode, key);
        }
        else
            MakeSureBothSideFieldsAreOfAssignableTypes(leftQuery, PreviousSetOperatorPositionKey(), key);

        MutableSetOperatorFieldPositions.Add(key, CreateSetOperatorPositionIndexes(keyProjection, keys));
        MutableSetOperatorFieldTypes.Add(key, CreateSetOperatorPositionTypes(keyProjection, keys));

        var rightMethodName = TraversalFrame.PopMethod(VisitorName, "Visit(SetOperatorNode).RightMethod");
        var leftMethodName = TraversalFrame.PopMethod(VisitorName, "Visit(SetOperatorNode).LeftMethod");

        var methodName = $"{leftMethodName}_{setOperatorName}_{rightMethodName}";
        TraversalFrame.PushMethod(methodName);
        _sourceBinding.CurrentScope.ScopeSymbolTable.AddSymbol(
            methodName,
            _sourceBinding.CurrentScope.Child[0].ScopeSymbolTable.GetSymbol(leftQuery.From.Alias)
        );

        PushSemanticNode(CreateSetOperatorNode(setOperatorName, node, keys, left, right));
    }
}
