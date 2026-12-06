using System.Text;
using Musoq.Parser.Helpers;
using Musoq.Parser.Nodes.From;

namespace Musoq.Parser.Nodes;

public class QueryNode : Node
{
    public QueryNode(
        SelectNode select,
        FromNode from,
        WhereNode? where,
        GroupByNode? groupBy,
        OrderByNode? orderBy,
        SkipNode? skip,
        TakeNode? take
    )
        : this(select, from, where, groupBy, orderBy, skip, take, null, null, default) { }

    public QueryNode(
        SelectNode select,
        FromNode from,
        WhereNode? where,
        GroupByNode? groupBy,
        OrderByNode? orderBy,
        SkipNode? skip,
        TakeNode? take,
        WindowNode? window
    )
        : this(select, from, where, groupBy, orderBy, skip, take, window, null, default) { }

    public QueryNode(
        SelectNode select,
        FromNode from,
        WhereNode? where,
        GroupByNode? groupBy,
        OrderByNode? orderBy,
        SkipNode? skip,
        TakeNode? take,
        TextSpan span
    )
        : this(select, from, where, groupBy, orderBy, skip, take, null, null, span) { }

    public QueryNode(
        SelectNode select,
        FromNode from,
        WhereNode? where,
        GroupByNode? groupBy,
        OrderByNode? orderBy,
        SkipNode? skip,
        TakeNode? take,
        WindowNode? window,
        TextSpan span
    )
        : this(select, from, where, groupBy, orderBy, skip, take, window, null, span) { }

    public QueryNode(
        SelectNode select,
        FromNode from,
        WhereNode? where,
        GroupByNode? groupBy,
        OrderByNode? orderBy,
        SkipNode? skip,
        TakeNode? take,
        WindowNode? window,
        QualifyNode? qualify,
        TextSpan span
    )
    {
        ArgumentNullException.ThrowIfNull(select);
        ArgumentNullException.ThrowIfNull(from);
        Select = select;
        From = from;
        Where = where;
        GroupBy = groupBy;
        OrderBy = orderBy;
        Skip = skip;
        Take = take;
        Window = window;
        Qualify = qualify;
        Id =
            $"{nameof(QueryNode)}{select.Id}{from.Id}{where?.Id}{groupBy?.Id}{orderBy?.Id}{skip?.Id}{take?.Id}{window?.Id}{qualify?.Id}";

        // Compute span from first to last clause
        if (span.IsEmpty)
        {
            var nodes = new Node?[] { select, from, where, groupBy, orderBy, skip, take, window, qualify };
            Span = ComputeSpan(nodes);
            FullSpan = Span;
        }
        else
        {
            Span = span;
            FullSpan = span;
        }
    }

    public SelectNode Select { get; }

    public FromNode From { get; }

    public WhereNode? Where { get; }

    public GroupByNode? GroupBy { get; }

    public OrderByNode? OrderBy { get; }

    public SkipNode? Skip { get; }

    public TakeNode? Take { get; }

    public WindowNode? Window { get; }

    public QualifyNode? Qualify { get; }

    public override Type? ReturnType => null;

    public override string Id { get; }

    public override void Accept(IExpressionVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        visitor.Visit(this);
    }

    public override string ToString()
    {
        var builder = new StringBuilder();
        var unpivot = From is ExpressionFromNode expression
            ? expression.Expression as UnpivotFromNode
            : From as UnpivotFromNode;

        if (unpivot != null && CanUseUnpivotSyntax())
            builder.Append(unpivot.ToString());
        else
        {
            builder.Append(Select.ToString());
            if (unpivot != null)
                builder.Append($"from ({unpivot}) {SqlIdentifierText.FormatAlias(unpivot.Alias)}");
            else
                AppendClause(builder, From);
        }

        foreach (var clause in new Node?[] { Where, GroupBy, Window, Qualify, OrderBy, Skip, Take })
            AppendClause(builder, clause);
        return builder.ToString();
    }

    private bool CanUseUnpivotSyntax() =>
        Where == null
        && GroupBy == null
        && Window == null
        && Qualify == null
        && !Select.IsDistinct
        && Select.Fields
            is [{ HasExplicitFieldName: false, Expression: AllColumnsNode { Alias: null, HasModifiers: false } }];

    private static void AppendClause(StringBuilder builder, Node? clause)
    {
        if (clause == null)
            return;

        var sql = clause.ToString();
        if (sql.Length > 0 && builder[^1] != ' ' && sql[0] != ' ')
            builder.Append(' ');
        builder.Append(sql);
    }
}
