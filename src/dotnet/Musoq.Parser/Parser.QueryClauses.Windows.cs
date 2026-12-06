using System.Collections.Generic;
using Musoq.Parser.Diagnostics;
using Musoq.Parser.Exceptions;
using Musoq.Parser.Nodes;
using Musoq.Parser.Tokens;

namespace Musoq.Parser;

public partial class Parser
{
    private WindowNode? ComposeWindowClause()
    {
        using var sourceRegion = _sourceCapture?.Begin(Syntax.SyntaxKind.WindowClause, Current);
        if (Current.TokenType != TokenType.Window)
            return null;

        var windowToken = ConsumeAndGetToken(TokenType.Window);

        var definitions = new List<WindowDefinitionNode>();

        do
        {
            if (definitions.Count > 0)
                Consume(TokenType.Comma);

            var nameToken = ConsumeWindowName("in the WINDOW clause");

            Consume(TokenType.As);

            var spec = ComposeWindowSpecification();
            definitions.Add(
                (WindowDefinitionNode)
                    new WindowDefinitionNode(nameToken.Value, spec).WithSpan(nameToken.Span.Through(spec.Span))
            );
        } while (Current.TokenType == TokenType.Comma);

        return (WindowNode)
            new WindowNode(definitions.ToArray()).WithSpan(windowToken.Span.Through(definitions[^1].Span));
    }

    private WindowSpecificationNode ComposeWindowSpecification()
    {
        using var sourceRegion = _sourceCapture?.Begin(Syntax.SyntaxKind.WindowSpecification, Current);
        var openingToken = ConsumeAndGetToken(TokenType.LeftParenthesis);

        FieldNode[]? partitionFields = null;
        FieldOrderedNode[]? orderByFields = null;

        if (Current.TokenType == TokenType.PartitionBy)
        {
            Consume(TokenType.PartitionBy);
            partitionFields = ComposeWindowPartitionFields();
        }

        if (Current.TokenType == TokenType.OrderBy)
        {
            Consume(TokenType.OrderBy);
            orderByFields = ComposeWindowOrderedFields();
        }

        RejectUnsupportedWindowFrameSyntax();
        var frame = ComposeWindowFrame();
        RejectUnsupportedWindowFrameSyntax();

        var closingToken = ConsumeAndGetToken(TokenType.RightParenthesis);

        return (WindowSpecificationNode)
            new WindowSpecificationNode(partitionFields, orderByFields, frame).WithSpan(
                openingToken.Span.Through(closingToken.Span)
            );
    }

    private QualifyNode? ComposeQualify()
    {
        using var sourceRegion = _sourceCapture?.Begin(Syntax.SyntaxKind.QualifyClause, Current);
        if (!IsContextualKeyword("qualify"))
            return null;

        _sourceCapture?.Mark(Current, Syntax.SyntaxTokenRole.Keyword);
        Consume(Current.TokenType);

        return new QualifyNode(ComposeOperations());
    }

    private bool IsContextualKeyword(string keyword)
    {
        return Current.Value?.Equals(keyword, StringComparison.OrdinalIgnoreCase) == true;
    }

    private Node TryComposeWindowFunction(AccessMethodNode methodNode)
    {
        if (Current.TokenType == TokenType.Over)
        {
            Consume(TokenType.Over);

            if (Current.TokenType == TokenType.LeftParenthesis)
            {
                var spec = ComposeWindowSpecification();
                return ((WindowFunctionNode)new WindowFunctionNode(methodNode, spec)).WithSpan(
                    methodNode.Span.Through(spec.Span)
                );
            }

            var windowNameToken = ConsumeWindowName("after OVER");
            return ((WindowFunctionNode)new WindowFunctionNode(methodNode, windowNameToken.Value)).WithSpan(
                methodNode.Span.Through(windowNameToken.Span)
            );
        }

        if (
            Current is FunctionToken { Value: var funcName }
            && funcName.Equals("over", StringComparison.OrdinalIgnoreCase)
        )
        {
            _sourceCapture?.Mark(Current, Syntax.SyntaxTokenRole.Keyword);
            Consume(TokenType.Function);
            var spec = ComposeWindowSpecification();
            return ((WindowFunctionNode)new WindowFunctionNode(methodNode, spec)).WithSpan(
                methodNode.Span.Through(spec.Span)
            );
        }

        return methodNode;
    }

    private Token ConsumeWindowName(string context)
    {
        if (
            Current.TokenType is not (TokenType.Identifier or TokenType.Word)
            && !SqlKeywordTokenFacts.IsContextualExpressionIdentifier(Current.TokenType)
        )
            throw new SyntaxException(
                $"Expected a window name {context}. Use an identifier or a bracket-quoted name.",
                _lexer.AlreadyResolvedQueryPart,
                DiagnosticCode.MQ2001_UnexpectedToken,
                Current.Span
            );

        _sourceCapture?.Mark(Current, Syntax.SyntaxTokenRole.Identifier);
        return ConsumeAndGetToken(Current.TokenType);
    }
}
