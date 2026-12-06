using Musoq.Parser.Tokens;

namespace Musoq.Parser.Nodes;

public sealed class QuantifiedSubqueryNode(Node left, TokenType comparison, TokenType quantifier, Node subquery)
    : ExistsQueryNode(subquery)
{
    public Node Left { get; } = left;
    public TokenType Comparison { get; } = comparison;
    public TokenType Quantifier { get; } = quantifier;
    public override Type ReturnType => typeof(bool?);
    public override string Id { get; } = $"Quantified:{left.Id}:{comparison}:{quantifier}:{subquery.Id}";

    public override string ToString() =>
        $"{InfixExpressionText.FormatPredicateOperand(Left)} {ComparisonText(Comparison)} {QuantifierText(Quantifier)} ({Subquery})";

    private static string ComparisonText(TokenType type) =>
        type switch
        {
            TokenType.Equality => EqualityToken.TokenText,
            TokenType.Diff => DiffToken.TokenText,
            TokenType.Less => LessToken.TokenText,
            TokenType.LessEqual => LessEqualToken.TokenText,
            TokenType.Greater => GreaterToken.TokenText,
            TokenType.GreaterEqual => GreaterEqualToken.TokenText,
            _ => throw new InvalidOperationException($"{type} is not a quantified comparison operator."),
        };

    private static string QuantifierText(TokenType type) =>
        type switch
        {
            TokenType.Any => AnyToken.TokenText,
            TokenType.Some => SomeToken.TokenText,
            TokenType.All => AllToken.TokenText,
            _ => throw new InvalidOperationException($"{type} is not a subquery quantifier."),
        };
}
