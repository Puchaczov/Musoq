using Musoq.Parser.Diagnostics;
using Musoq.Parser.Exceptions;
using Musoq.Parser.Nodes;
using Musoq.Parser.Tokens;

namespace Musoq.Parser;

public partial class Parser
{
    private QueryNode ComposeQuery()
    {
        using var sourceRegion = _sourceCapture?.Begin(Syntax.SyntaxKind.Query, Current);
        QueryNode query;
        if (Current.TokenType == TokenType.Select)
            query = ComposeRegularQuery();
        else if (Current.TokenType == TokenType.From)
            query = ComposeReorderedQuery();
        else if (Current.TokenType == TokenType.Pivot)
            query = ComposePivotQuery();
        else if (Current.TokenType == TokenType.Unpivot)
            query = ComposeUnpivotQuery();
        else
            throw new SyntaxException(
                "Cannot recognize if query is regular or reordered.",
                _lexer.AlreadyResolvedQueryPart,
                DiagnosticCode.MQ2030_UnsupportedSyntax,
                Current.Span
            );
        return query;
    }

    private QueryNode ComposeRegularQuery()
    {
        using var sourceRegion = _sourceCapture?.Begin(Syntax.SyntaxKind.Query, Current);
        PushFromAliasesScope();
        try
        {
            _fromPosition += 1;
            var selectNode = ComposeSelectNode();
            if (Current.TokenType != TokenType.From)
            {
                var code = Current.TokenType
                    is TokenType.GroupBy
                        or TokenType.Having
                        or TokenType.OrderBy
                        or TokenType.Take
                        or TokenType.Skip
                        or TokenType.RightParenthesis
                        or TokenType.Comma
                    ? DiagnosticCode.MQ2001_UnexpectedToken
                    : DiagnosticCode.MQ2004_MissingFromClause;
                throw new SyntaxException(
                    Current.TokenType == TokenType.RightParenthesis
                        ? "Unexpected RightParenthesis while parsing the SELECT projection."
                        : "A regular SELECT query must contain a FROM clause.",
                    _lexer.AlreadyResolvedQueryPart,
                    code,
                    KeywordMisspellingFacts.GetFromDiagnosticSpan(Current, _lexer.Input)
                );
            }

            var fromNode = ComposeFrom();
            var fromExpression = ComposeJoinOrApply(fromNode);
            var whereNode = ComposeWhere(false);
            var groupBy = ComposeGroupByNode();
            var window = ComposeWindowClause();
            var qualify = ComposeQualify();
            return new QueryNode(
                selectNode,
                fromExpression,
                whereNode,
                groupBy,
                null,
                null,
                null,
                window,
                qualify,
                default
            );
        }
        finally
        {
            PopFromAliasesScope();
        }
    }

    private QueryNode ComposeReorderedQuery()
    {
        using var sourceRegion = _sourceCapture?.Begin(Syntax.SyntaxKind.Query, Current);
        PushFromAliasesScope();
        try
        {
            _fromPosition += 1;
            var fromNode = ComposeFrom();
            var fromExpression = ComposeJoinOrApply(fromNode);
            var whereNode = ComposeWhere(false);
            var groupBy = ComposeGroupByNode();
            var window = ComposeWindowClause();
            var selectNode = ComposeSelectNode();
            var qualify = ComposeQualify();
            return new QueryNode(
                selectNode,
                fromExpression,
                whereNode,
                groupBy,
                null,
                null,
                null,
                window,
                qualify,
                default
            );
        }
        finally
        {
            PopFromAliasesScope();
        }
    }

    private OrderByNode? ComposeOrderBy()
    {
        using var sourceRegion = _sourceCapture?.Begin(Syntax.SyntaxKind.OrderByClause, Current);
        if (Current.TokenType != TokenType.OrderBy)
            return null;

        Consume(TokenType.OrderBy);
        return new OrderByNode(ComposeOrderedFields());
    }

    private TakeNode? ComposeTake()
    {
        if (Current.TokenType == TokenType.Take)
        {
            var keyword = ConsumeAndGetToken(TokenType.Take);
            var intNode = ComposeSliceCount("TAKE");

            return (TakeNode)new TakeNode(intNode).WithFullSpan(keyword.Span.Through(intNode.Span));
        }

        return null;
    }

    private SkipNode? ComposeSkip()
    {
        if (Current.TokenType == TokenType.Skip)
        {
            Consume(TokenType.Skip);
            var intNode = ComposeSliceCount("SKIP");

            return new SkipNode(intNode);
        }

        return null;
    }

    private GroupByNode? ComposeGroupByNode()
    {
        using var sourceRegion = _sourceCapture?.Begin(Syntax.SyntaxKind.GroupByClause, Current);
        if (Current.TokenType != TokenType.GroupBy)
            return null;
        Consume(TokenType.GroupBy);
        if (Current.TokenType == TokenType.Comma)
            throw new SyntaxException(
                "Unnecessary comma found after GROUP BY clause.",
                _lexer.AlreadyResolvedQueryPart
            );
        if (Current.TokenType == TokenType.All)
            return ComposeGroupByAllNode();
        if (Current.TokenType == TokenType.Having)
            throw ParserDiagnosticFacts.MissingGroupByColumn(_lexer.AlreadyResolvedQueryPart, Current.Span);

        var fields = ComposeFields();
        foreach (var field in fields)
            if (
                field.Expression is IdentifierNode identifier
                && identifier.Name.Equals("all", StringComparison.OrdinalIgnoreCase)
            )
                throw GroupByAllWithExplicitFields(field.Expression.SpanOrEmpty());

        if (Previous?.TokenType == TokenType.Comma && Current.TokenType == TokenType.EndOfFile)
            throw new SyntaxException(
                "Unnecessary comma found after GROUP BY clause.",
                _lexer.AlreadyResolvedQueryPart
            );

        if (fields.Length == 0)
            throw new SyntaxException(
                "GROUP BY requires at least one field.",
                _lexer.AlreadyResolvedQueryPart,
                DiagnosticCode.MQ2006_MissingGroupByColumn,
                Current.Span
            );
        if (Current.TokenType != TokenType.Having)
            return new GroupByNode(fields, null);

        Consume(TokenType.Having);

        var having = new HavingNode(ComposeOperations());

        return new GroupByNode(fields, having);
    }
}
