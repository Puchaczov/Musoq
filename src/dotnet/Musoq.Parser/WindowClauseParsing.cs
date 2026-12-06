using System.Collections.Generic;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Exceptions;
using Musoq.Parser.Nodes;
using Musoq.Parser.Tokens;

namespace Musoq.Parser;

public partial class Parser
{
    private FieldNode[] ComposeWindowPartitionFields()
    {
        var fields = new List<FieldNode>();
        var i = 0;

        do
        {
            var fieldExpression = ComposeOperations();
            fields.Add(new FieldNode(fieldExpression, i++, string.Empty));

            if (Current.TokenType != TokenType.Comma)
                break;

            var comma = ConsumeAndGetToken(TokenType.Comma);
            if (
                Current.TokenType == TokenType.RightParenthesis
                || Current.TokenType == TokenType.OrderBy
                || LooksLikeWindowFrame()
            )
                throw new SyntaxException(
                    "Window PARTITION BY list has a trailing comma. Add another expression or remove the comma.",
                    _lexer.AlreadyResolvedQueryPart,
                    DiagnosticCode.MQ2014_TrailingComma,
                    comma.Span
                );
        } while (true);

        return fields.ToArray();
    }

    private FieldOrderedNode[] ComposeWindowOrderedFields()
    {
        var fields = new List<FieldOrderedNode>();
        var i = 0;

        do
        {
            var expression = ComposeOperations();
            RejectUnsupportedWindowFrameSyntax();
            fields.Add(ConsumeFieldOrdering(expression, i++));

            if (Current.TokenType != TokenType.Comma)
                break;

            var comma = ConsumeAndGetToken(TokenType.Comma);
            if (Current.TokenType == TokenType.RightParenthesis || LooksLikeWindowFrame())
                throw new SyntaxException(
                    "Window ORDER BY list has a trailing comma. Add another expression or remove the comma.",
                    _lexer.AlreadyResolvedQueryPart,
                    DiagnosticCode.MQ2014_TrailingComma,
                    comma.Span
                );
        } while (true);

        return fields.ToArray();
    }

    private WindowFrameNode? ComposeWindowFrame()
    {
        using var sourceRegion = _sourceCapture?.Begin(Syntax.SyntaxKind.WindowFrame, Current);
        if (!IsContextualKeyword("rows") && !IsContextualKeyword("range"))
            return null;

        var frameType = IsContextualKeyword("rows") ? WindowFrameType.Rows : WindowFrameType.Range;

        Consume(Current.TokenType);

        if (Current.Value?.Equals("between", StringComparison.OrdinalIgnoreCase) == true)
        {
            Consume(TokenType.Between);
            var start = ComposeWindowFrameBound();

            if (Current.TokenType != TokenType.And)
                throw WindowFrameSyntaxError("Expected 'AND' after frame start bound.");
            Consume(TokenType.And);

            var end = ComposeWindowFrameBound();
            return new WindowFrameNode(frameType, start, end);
        }

        var singleBound = ComposeWindowFrameBound();
        var implicitEnd = new WindowFrameBoundNode(WindowFrameBoundType.CurrentRow);
        return new WindowFrameNode(frameType, singleBound, implicitEnd);
    }

    private WindowFrameBoundNode ComposeWindowFrameBound()
    {
        if (IsContextualKeyword("unbounded"))
        {
            Consume(Current.TokenType);
            if (IsContextualKeyword("preceding"))
            {
                Consume(Current.TokenType);
                return new WindowFrameBoundNode(WindowFrameBoundType.UnboundedPreceding);
            }
            if (IsContextualKeyword("following"))
            {
                Consume(Current.TokenType);
                return new WindowFrameBoundNode(WindowFrameBoundType.UnboundedFollowing);
            }

            throw WindowFrameSyntaxError("Expected 'PRECEDING' or 'FOLLOWING' after 'UNBOUNDED'.");
        }

        if (Current.TokenType == TokenType.CurrentRow)
        {
            Consume(TokenType.CurrentRow);
            return new WindowFrameBoundNode(WindowFrameBoundType.CurrentRow);
        }

        const string negativeOffsetMessage = "Window frame offsets must be non-negative integers.";
        if (Current.TokenType == TokenType.Hyphen && _lexer.Peek() is IntegerToken separateOffset)
            throw WindowFrameSyntaxError(negativeOffsetMessage, span: Current.Span.Through(separateOffset.Span));

        if (Current is IntegerToken offsetToken)
        {
            if (offsetToken.Value.StartsWith('-'))
                throw WindowFrameSyntaxError(negativeOffsetMessage);

            int offset;
            try
            {
                offset = int.Parse(offsetToken.Value, System.Globalization.CultureInfo.InvariantCulture);
            }
            catch (Exception ex) when (IsNumericConstructionFailure(ex))
            {
                throw NumericLiteralOutOfRange(offsetToken, ex);
            }

            Consume(TokenType.Integer);

            if (IsContextualKeyword("preceding"))
            {
                Consume(Current.TokenType);
                return new WindowFrameBoundNode(WindowFrameBoundType.OffsetPreceding, offset);
            }
            if (IsContextualKeyword("following"))
            {
                Consume(Current.TokenType);
                return new WindowFrameBoundNode(WindowFrameBoundType.OffsetFollowing, offset);
            }

            throw WindowFrameSyntaxError("Expected 'PRECEDING' or 'FOLLOWING' after integer offset.");
        }

        throw WindowFrameSyntaxError(
            "Expected window frame bound (UNBOUNDED PRECEDING/FOLLOWING, CURRENT ROW, or N PRECEDING/FOLLOWING)."
        );
    }

    private SyntaxException WindowFrameSyntaxError(
        string message,
        DiagnosticCode code = DiagnosticCode.MQ2001_UnexpectedToken,
        TextSpan? span = null
    )
    {
        return new SyntaxException(message, _lexer.AlreadyResolvedQueryPart, code, span ?? Current.Span);
    }

    private void RejectUnsupportedWindowFrameSyntax()
    {
        if (Current.TokenType is not (TokenType.Identifier or TokenType.Word))
            return;

        if (Current.Span.Length != Current.Value.Length)
            return;

        if (IsContextualKeyword("groups") && _lexer.Peek().TokenType == TokenType.Between)
            throw WindowFrameSyntaxError(
                "GROUPS window frames are not supported. Use ROWS or RANGE.",
                DiagnosticCode.MQ2030_UnsupportedSyntax
            );

        if (IsContextualKeyword("exclude"))
            throw WindowFrameSyntaxError(
                "Window frame EXCLUDE is not supported.",
                DiagnosticCode.MQ2030_UnsupportedSyntax
            );
    }

    private bool LooksLikeWindowFrame()
    {
        if (
            Current.TokenType is not (TokenType.Identifier or TokenType.Word)
            || IsBracketedIdentifier(Current)
            || !IsContextualKeyword("rows") && !IsContextualKeyword("range")
        )
            return false;

        var bound = _lexer.Peek();
        return bound.TokenType is TokenType.Between or TokenType.CurrentRow or TokenType.Integer
            || bound.Value.Equals("unbounded", StringComparison.OrdinalIgnoreCase);
    }
}
