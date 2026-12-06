using Musoq.Parser.Diagnostics;
using Musoq.Parser.Exceptions;
using Musoq.Parser.Nodes;
using Musoq.Parser.Tokens;

namespace Musoq.Parser;

public partial class Parser
{
    private Node ComposeSliceCount(string clause)
    {
        using var sourceRegion = _sourceCapture?.Begin(Syntax.SyntaxKind.PagingClause, Current);
        Node count;
        if (Current.TokenType == TokenType.ParameterReference)
        {
            var reference = ConsumeAndGetToken(TokenType.ParameterReference);
            count = new ParameterReferenceNode(reference.Value, null, reference.Span);
        }
        else
        {
            if (Current.TokenType != TokenType.Integer)
                throw InvalidSliceCount(clause, Current.Span);

            var countToken = Current;
            var integer = ComposeInteger();
            if (countToken.Value.StartsWith("-", StringComparison.Ordinal) || IsNegativeInteger(integer))
                throw InvalidSliceCount(clause, countToken.Span);
            count = integer;
        }

        if (
            GetArithmeticPrecedence(Current.TokenType) >= 0
            || IsEqualityOperator(Current)
            || Current.TokenType is TokenType.DoubleColon or TokenType.LeftSquareBracket
        )
            throw new SyntaxException(
                $"{clause} count must be a non-negative integer literal or a direct $name reference.",
                _lexer.AlreadyResolvedQueryPart,
                DiagnosticCode.MQ2038_InvalidSliceCount,
                Current.Span
            );

        return count;
    }

    private static bool IsNegativeInteger(IntegerNode intNode)
    {
        return intNode.ObjValue switch
        {
            int i => i < 0,
            long l => l < 0,
            short s => s < 0,
            sbyte sb => sb < 0,
            _ => false,
        };
    }

    private SyntaxException InvalidSliceCount(string clause, TextSpan span)
    {
        return new SyntaxException(
            $"{clause} count must be a non-negative integer.",
            _lexer.AlreadyResolvedQueryPart,
            DiagnosticCode.MQ2038_InvalidSliceCount,
            span
        );
    }
}
