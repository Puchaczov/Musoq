using System.Collections.Generic;
using Musoq.Evaluator.Exceptions;
using Musoq.Parser;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Nodes;
using Musoq.Parser.Nodes.From;

namespace Musoq.Evaluator.Visitors;

public partial class BuildMetadataAndInferTypesVisitor
{
    public override void Visit(JoinFromNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        var tieBreakNode = node.TieBreak == null ? null : PopSemanticNode();
        if (tieBreakNode is not null && tieBreakNode is not FieldOrderedNode)
            throw VisitorException.CreateForProcessingFailure(
                nameof(BuildMetadataAndInferTypesVisitor),
                nameof(Visit),
                "ASOF JOIN tie-break expression did not produce an ordered field."
            );

        var tieBreak = tieBreakNode as FieldOrderedNode;
        var expression = PopSemanticNode();
        var joinedTableNode = PopSemanticNode();
        var sourceNode = PopSemanticNode();
        if (joinedTableNode is not FromNode joinedTable || sourceNode is not FromNode source)
            throw VisitorException.CreateForProcessingFailure(
                nameof(BuildMetadataAndInferTypesVisitor),
                nameof(Visit),
                "JOIN inputs did not produce source nodes."
            );

        if (node.JoinType is JoinType.AsOf or JoinType.AsOfLeft)
            ValidateAsOfJoinCondition(expression, source, joinedTable, tieBreak);
        else
            ValidateExpressionIsBoolean(expression, "JOIN ON");

        if (node is Parser.JoinFromNode { ScalarSubqueryId: { } scalarId })
            _semanticState.Subqueries.RecordScalarComparison(scalarId, joinedTable.Alias, expression);

        var joinedFrom = new Parser.JoinFromNode(
            source,
            joinedTable,
            expression,
            node.JoinType,
            tieBreak,
            node.WithOrdinality
        );
        _sourceBinding.Identifier = joinedFrom.Alias;
        PushSemanticNode(joinedFrom);
    }

    internal IReadOnlySet<string>? MixedKeyScalarSubqueries => _semanticState.Subqueries.MixedKeyScalarSubqueries;

    private void ValidateAsOfJoinCondition(
        Node expression,
        FromNode source,
        FromNode joinedTable,
        FieldOrderedNode? tieBreak
    )
    {
        if (ContainsOrNode(expression))
        {
            ReportOrThrowAsOfDiagnostic(
                DiagnosticCode.MQ3038_AsOfJoinOrNotSupported,
                "ASOF JOIN ON clause does not support OR.",
                expression.Span
            );
            return;
        }

        var (inequalities, equalities, unsupportedCondition) = CollectConditions(expression);

        if (inequalities.Count == 0)
        {
            ReportOrThrowAsOfDiagnostic(
                DiagnosticCode.MQ3036_AsOfJoinMissingInequality,
                "ASOF JOIN requires at least one inequality condition (>=, >, <=, <).",
                expression.Span
            );
            return;
        }

        if (inequalities.Count > 1)
        {
            ReportOrThrowAsOfDiagnostic(
                DiagnosticCode.MQ3037_AsOfJoinMultipleInequalities,
                $"ASOF JOIN supports exactly one inequality condition. Found {inequalities.Count}.",
                expression.Span
            );
            return;
        }

        if (unsupportedCondition is not null)
        {
            ReportOrThrowAsOfDiagnostic(
                DiagnosticCode.MQ3121_AsOfJoinUnsupportedOnCondition,
                "ASOF JOIN ON supports equality partitions and one ordered comparison (>=, >, <=, <).",
                unsupportedCondition.SpanOrEmpty()
            );
            return;
        }

        var inequality = inequalities[0];
        var sources = new AsOfJoinSourceReferences(source, joinedTable);
        ValidateComparisonSides(inequality, sources);
        if (equalities is not null)
            foreach (var equality in equalities)
                ValidateComparisonSides(equality, sources);
        ValidateInequalityColumnIsOrderable(inequality);
        ValidateTieBreakReferencesRightSide(tieBreak, sources);
        ValidateTieBreakColumnIsOrderable(tieBreak);
    }

    private static bool ContainsOrNode(Node node)
    {
        if (node is OrNode)
            return true;

        if (node is AndNode and)
            return ContainsOrNode(and.Left) || ContainsOrNode(and.Right);

        return false;
    }

    private static (List<BinaryNode> Inequalities, List<EqualityNode>? Equalities, Node? Unsupported) CollectConditions(
        Node node
    )
    {
        var inequalities = new List<BinaryNode>();
        List<EqualityNode>? equalities = null;
        Node? unsupported = null;
        var stack = new Stack<Node>();
        stack.Push(node);

        while (stack.Count > 0)
        {
            var current = stack.Pop();

            if (current is AndNode and)
            {
                stack.Push(and.Right);
                stack.Push(and.Left);
                continue;
            }

            if (current is BinaryNode binary && IsInequalityNode(binary))
                inequalities.Add(binary);
            else if (current is EqualityNode equality)
                (equalities ??= []).Add(equality);
            else
                unsupported ??= current;
        }

        return (inequalities, equalities, unsupported);
    }

    private static bool IsInequalityNode(BinaryNode node)
    {
        return node is GreaterNode or LessNode or GreaterOrEqualNode or LessOrEqualNode;
    }

    private void ValidateComparisonSides(BinaryNode comparison, AsOfJoinSourceReferences sources)
    {
        var left = sources.GetSides(comparison.Left);
        var right = sources.GetSides(comparison.Right);
        if (
            (left, right)
            is
                (AsOfJoinSourceReferences.Side.Left, AsOfJoinSourceReferences.Side.Right)
                or
                (AsOfJoinSourceReferences.Side.Right, AsOfJoinSourceReferences.Side.Left)
        )
            return;

        if (comparison is not EqualityNode && (left | right) != AsOfJoinSourceReferences.Side.Both)
        {
            ReportOrThrowAsOfDiagnostic(
                DiagnosticCode.MQ3039_AsOfJoinInequalityMustReferenceBothSides,
                "ASOF JOIN inequality must reference columns from both sides.",
                comparison.Span
            );
            return;
        }

        ReportOrThrowAsOfDiagnostic(
            DiagnosticCode.MQ3122_AsOfJoinComparisonRequiresOppositeSides,
            "ASOF JOIN ON comparisons must use one operand from each side of the join.",
            comparison.SpanOrEmpty()
        );
    }

    private void ValidateTieBreakReferencesRightSide(FieldOrderedNode? tieBreak, AsOfJoinSourceReferences sources)
    {
        if (tieBreak == null)
            return;

        if (!sources.ReferencesOnlyRightSide(tieBreak.Expression))
            ReportOrThrowAsOfDiagnostic(
                DiagnosticCode.MQ3119_AsOfJoinTieBreakRequiresRightSide,
                "ASOF JOIN TIE BREAK BY expression must reference only right-side columns.",
                tieBreak.SpanOrEmpty()
            );
    }

    private void ValidateInequalityColumnIsOrderable(BinaryNode inequality)
    {
        ThrowIfNotOrderable(inequality.Left.ReturnType, inequality.Span);
        ThrowIfNotOrderable(inequality.Right.ReturnType, inequality.Span);
    }

    private void ValidateTieBreakColumnIsOrderable(FieldOrderedNode? tieBreak)
    {
        if (tieBreak == null)
            return;

        var type = tieBreak.Expression.ReturnType;
        if (type is not null)
            type = Nullable.GetUnderlyingType(type) ?? type;

        if (type is not null && IsOrderableType(type))
            return;

        var message = type is null
            ? "ASOF JOIN TIE BREAK BY expression type could not be inferred."
            : $"ASOF JOIN TIE BREAK BY expression type '{type.Name}' is not orderable.";
        ReportOrThrowAsOfDiagnostic(
            DiagnosticCode.MQ3120_AsOfJoinTieBreakNotOrderable,
            message,
            tieBreak.SpanOrEmpty()
        );
    }

    private void ThrowIfNotOrderable(Type? columnType, TextSpan span)
    {
        if (columnType == null)
        {
            ReportOrThrowAsOfDiagnostic(
                DiagnosticCode.MQ3040_AsOfJoinInequalityColumnNotOrderable,
                "ASOF JOIN inequality column type could not be inferred.",
                span
            );
            return;
        }

        var underlying = Nullable.GetUnderlyingType(columnType) ?? columnType;

        if (!IsOrderableType(underlying))
            ReportOrThrowAsOfDiagnostic(
                DiagnosticCode.MQ3040_AsOfJoinInequalityColumnNotOrderable,
                $"ASOF JOIN inequality column type '{underlying.Name}' is not orderable.",
                span
            );
    }

    private void ReportOrThrowAsOfDiagnostic(DiagnosticCode code, string message, TextSpan span)
    {
        if (DiagnosticContext is not null)
        {
            DiagnosticContext.ReportError(code, message, span);
            return;
        }

        throw new VisitorException(
            nameof(BuildMetadataAndInferTypesVisitor),
            "ASOF JOIN validation",
            message,
            code,
            span
        );
    }

    private static bool IsOrderableType(Type type) => type.IsPrimitive || typeof(IComparable).IsAssignableFrom(type);
}
