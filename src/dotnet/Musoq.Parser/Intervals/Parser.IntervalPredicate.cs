using Musoq.Parser.Diagnostics;
using Musoq.Parser.Exceptions;
using Musoq.Parser.Nodes;
using Musoq.Parser.Tokens;

namespace Musoq.Parser;

public partial class Parser
{
    private bool IsIntervalOperator() =>
        Current.TokenType is TokenType.Identifier or TokenType.Function
        && Current.Span.Length == "overlaps".Length
        && Current.Value.Equals("overlaps", StringComparison.OrdinalIgnoreCase);

    private SyntaxException IntervalError(string message, string expected = "AND or OR") =>
        new(
            message,
            _lexer.AlreadyResolvedQueryPart,
            DiagnosticCode.MQ2049_InvalidIntervalPredicate,
            Current.Span,
            [new("expected", expected)],
            [DiagnosticAction.Suggestion($"Expected {expected} in (start1, end1) OVERLAPS (start2, end2).")]
        );

    private static bool IsIntervalOperandStart(TokenType type) =>
        type is TokenType.Identifier or TokenType.Function or TokenType.LeftParenthesis;

    private static AccessMethodNode PairValue(Node start, Node end, TextSpan span) =>
        new(new IntervalPairToken(span), new ArgsListNode([start, end]), null, false, null, string.Empty, span);

    private Node ComposeValueOverlap(Node left)
    {
        var op = ConsumeAndGetToken(Current.TokenType);
        Node right;
        if (Current.TokenType == TokenType.LeftParenthesis)
        {
            var open = ConsumeAndGetToken(TokenType.LeftParenthesis);
            right = IntervalEndpoint("second start");
            if (Current.TokenType == TokenType.Comma)
            {
                Consume(TokenType.Comma);
                var end = IntervalEndpoint("second end");
                right = PairValue(right, end, open.Span.Through(Current.Span));
            }
            RequireIntervalToken(TokenType.RightParenthesis, "Close the second interval.");
        }
        else
            right = ComposeArithmeticExpression(0);
        if (IsIntervalOperator() && IsIntervalOperandStart(_lexer.Peek().TokenType))
            throw IntervalError("OVERLAPS cannot be chained.");
        return new AccessMethodNode(
            new IntervalPredicateToken(op.Span),
            new ArgsListNode([left, right]),
            null,
            false,
            null,
            string.Empty,
            left.Span.Through(Previous!.Span)
        );
    }

    private Node ComposeIntervalPredicate(Token opening, Node start)
    {
        var comma = ConsumeAndGetToken(TokenType.Comma);
        var end = IntervalEndpoint("first end");
        RequireIntervalToken(TokenType.RightParenthesis, "Close the first interval after two endpoints.");
        if (!IsIntervalOperator())
            throw new SyntaxException(
                "A grouped expression is missing its closing parenthesis.",
                _lexer.AlreadyResolvedQueryPart,
                DiagnosticCode.MQ2010_MissingClosingParenthesis,
                new TextSpan(comma.Span.Start, 0)
            );
        if (_lexer.Peek().TokenType is TokenType.Identifier or TokenType.Function)
            return ComposeValueOverlap(PairValue(start, end, opening.Span.Through(Previous!.Span)));
        var op = ConsumeAndGetToken(Current.TokenType);
        RequireIntervalToken(TokenType.LeftParenthesis, "Open the second interval with '('.");
        var otherStart = IntervalEndpoint("second start");
        RequireIntervalToken(TokenType.Comma, "Separate the second start and end with a comma.");
        var otherEnd = IntervalEndpoint("second end");
        var closing = RequireIntervalToken(
            TokenType.RightParenthesis,
            "Close the second interval after two endpoints."
        );
        if (IsIntervalOperator() && _lexer.Peek().TokenType == TokenType.LeftParenthesis)
            throw IntervalError("OVERLAPS cannot be chained.");
        return new AccessMethodNode(
            new IntervalPredicateToken(op.Span),
            new ArgsListNode([start, end, otherStart, otherEnd]),
            null,
            false,
            null,
            string.Empty,
            opening.Span.Through(closing.Span)
        );
    }

    private Node IntervalEndpoint(string position)
    {
        if (Current.TokenType is TokenType.Comma or TokenType.RightParenthesis or TokenType.EndOfFile)
            throw IntervalError($"Missing interval endpoint ({position}).", position);
        return ComposeOperations();
    }

    private Token RequireIntervalToken(TokenType type, string message)
    {
        if (Current.TokenType != type)
            throw IntervalError(
                message,
                type switch
                {
                    TokenType.LeftParenthesis => "(",
                    TokenType.Comma => ",",
                    _ => ")",
                }
            );
        return ConsumeAndGetToken(type);
    }
}
