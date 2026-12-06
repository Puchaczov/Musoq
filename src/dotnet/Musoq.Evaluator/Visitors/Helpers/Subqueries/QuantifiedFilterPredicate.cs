using Musoq.Parser.Nodes;
using Musoq.Parser.Tokens;

namespace Musoq.Evaluator.Visitors.Helpers.Subqueries;

internal static class QuantifiedFilterPredicate
{
    internal static Node? Create(QuantifiedSubqueryNode node, Node left, SubqueryCorrelationInfo scope)
    {
        if (
            node.Subquery
                is not QueryNode
                {
                    GroupBy: null,
                    OrderBy: null,
                    Skip: null,
                    Take: null,
                    Window: null,
                    Qualify: null,
                    Select.IsDistinct: false
                } query
            || query.Select.Fields.Length != 1
            || !IsSimple(left)
            || !IsSimple(query.Select.Fields[0].Expression)
        )
            return null;
        if (node.Quantifier is TokenType.Any or TokenType.Some && node.Comparison == TokenType.Equality)
            return new InQueryNode(left, query).CopySpansFrom(node);
        var right = query.Select.Fields[0].Expression;
        // Moving the comparison inside the subquery must preserve both lexical bindings.
        if (right is not ConstantValueNode && string.IsNullOrEmpty(GetQualifier(right)))
            return null;
        if (left is not ConstantValueNode)
        {
            var qualifier = GetQualifier(left);
            if (
                string.IsNullOrEmpty(qualifier)
                || !scope.OuterAliases.Contains(qualifier)
                || scope.LocalAliases.Contains(qualifier)
            )
                return null;
        }
        Node predicate;
        if (node.Quantifier == TokenType.All)
            predicate = CreateAllQuantifiedPredicate(left, right, node);
        else
            predicate = CreateAnyQuantifiedPredicate(left, right, node);
        var where = query.Where is null ? predicate : new AndNode(query.Where.Expression, predicate);
        var body = new QueryNode(
            new SelectNode([
                new FieldNode(
                    new IntegerNode(1),
                    0,
                    node.Quantifier == TokenType.All && node.Comparison == TokenType.Greater
                        ? GeneratedSubqueryContract.GreaterAllKeySuffix
                        : "_quantified_key"
                ),
            ]),
            query.From,
            new WhereNode(where),
            null,
            null,
            null,
            null
        );
        var exists = new ExistsQueryNode(body);
        if (node.Quantifier == TokenType.All)
            return new NotNode(exists).CopySpansFrom(node);
        return exists.CopySpansFrom(node);
    }

    internal static bool IsSimple(Node node) =>
        node is AccessColumnNode or ConstantValueNode
        || IsPlainIdentifier(node)
        || node is DotNode dot && IsPlainIdentifier(dot.Root) && IsPlainIdentifier(dot.Expression);

    private static bool IsPlainIdentifier(Node node) =>
        node is IdentifierNode and not (AccessObjectArrayNode or AccessObjectKeyNode);

    private static string? GetQualifier(Node node) =>
        node switch
        {
            AccessColumnNode column => column.Alias,
            DotNode { Root: IdentifierNode alias } => alias.Name,
            _ => null,
        };

    private static AndNode CreateAnyQuantifiedPredicate(Node left, Node right, QuantifiedSubqueryNode source)
    {
        return new AndNode(
            new AndNode(
                new IsNullNode(CloneQuantifiedOperand(left), true),
                new IsNullNode(CloneQuantifiedOperand(right), true)
            ),
            CreateComparisonPredicate(CloneQuantifiedOperand(left), source.Comparison, CloneQuantifiedOperand(right))
                .CopySpansFrom(source)
        );
    }

    private static OrNode CreateAllQuantifiedPredicate(Node left, Node right, QuantifiedSubqueryNode source)
    {
        var lhs = CloneQuantifiedOperand(left);
        var rhs = CloneQuantifiedOperand(right);
        // Ordered comparisons against NaN and their opposite are both false.
        Node counterexample = source.Comparison switch
        {
            TokenType.Equality => new DiffNode(lhs, rhs).CopySpansFrom(source),
            TokenType.Diff => new EqualityNode(lhs, rhs).CopySpansFrom(source),
            _ => new NotNode(CreateComparisonPredicate(lhs, source.Comparison, rhs).CopySpansFrom(source)),
        };
        return new OrNode(
            new OrNode(
                new IsNullNode(CloneQuantifiedOperand(left), false),
                new IsNullNode(CloneQuantifiedOperand(right), false)
            ),
            counterexample
        );
    }

    private static Node CloneQuantifiedOperand(Node node)
    {
        return node switch
        {
            AccessColumnNode access => new AccessColumnNode(
                access.Name,
                access.Alias,
                access.ReturnType,
                access.Span,
                access.IntendedTypeName
            ),
            DotNode dot => new DotNode(
                CloneQuantifiedOperand(dot.Root),
                CloneQuantifiedOperand(dot.Expression),
                dot.IsTheMostInner,
                dot.Name,
                dot.ReturnType ?? typeof(void),
                dot.IntendedTypeName
            ),
            IdentifierNode identifier => new IdentifierNode(
                identifier.Name,
                identifier.ReturnType ?? typeof(void),
                identifier.Span
            ),
            _ => node,
        };
    }

    private static Node CreateComparisonPredicate(Node left, TokenType operatorType, Node right)
    {
        return operatorType switch
        {
            TokenType.GreaterEqual => new GreaterOrEqualNode(left, right),
            TokenType.Greater => new GreaterNode(left, right),
            TokenType.LessEqual => new LessOrEqualNode(left, right),
            TokenType.Less => new LessNode(left, right),
            TokenType.Equality => new EqualityNode(left, right),
            TokenType.Diff => new DiffNode(left, right),
            _ => throw new InvalidOperationException($"{operatorType} is not a comparison operator."),
        };
    }
}
