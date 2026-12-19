using System.Collections.Generic;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Musoq.Targets.CSharpClr;

public sealed partial class ExecutionCSharpRenderer
{
    private static IReadOnlyList<StatementSyntax> CreateQueryRunContextAliasStatements(
        bool useQueryRunContext,
        bool useInstanceSender = true,
        bool includePhaseAlias = true,
        bool includeProgressAlias = true,
        bool includeProgressContextAlias = true,
        string? queryIdentifier = null,
        bool usesTolerantInterpretation = false
    )
    {
        if (useQueryRunContext)
        {
            List<StatementSyntax> aliases =
            [
                SyntaxFactory.ParseStatement("var provider = queryContext.Provider!;"),
                SyntaxFactory.ParseStatement(
                    "var sourceRuntimeSettingsBySourceContextId = queryContext.SourceRuntimeSettingsBySourceContextId;"
                ),
                SyntaxFactory.ParseStatement("var sourceExecutionPlans = queryContext.SourceExecutionPlans;"),
                SyntaxFactory.ParseStatement("var logger = queryContext.Logger!;"),
                SyntaxFactory.ParseStatement("var token = queryContext.CancellationToken;"),
                SyntaxFactory.ParseStatement(
                    usesTolerantInterpretation
                        ? "var __musoqProgressContext = global::Musoq.Runtime.TolerantInterpretation.Bind(queryContext);"
                        : "var __musoqProgressContext = queryContext.QueryProgress == null ? null : queryContext;"
                ),
                SyntaxFactory.ParseStatement(
                    "Action<string, QueryPhase> OnPhaseChanged = queryContext.NotifyPhaseChanged;"
                ),
                SyntaxFactory.ParseStatement(
                    "DataSourceEventHandler OnDataSourceProgress = queryContext.NotifyDataSourceProgress;"
                ),
            ];
            if (includeProgressAlias)
                aliases.Add(
                    SyntaxFactory.ParseStatement(
                        "QueryProgressEventHandler OnQueryProgress = queryContext.QueryProgress;"
                    )
                );
            return aliases;
        }

        var sender = useInstanceSender ? "this" : "null";
        var effectiveQueryIdentifier = queryIdentifier ?? "compiled";
        var escapedQueryIdentifier = effectiveQueryIdentifier
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\"", "\\\"", StringComparison.Ordinal);
        var statements = new List<StatementSyntax>();
        if (includeProgressAlias)
            statements.Add(SyntaxFactory.ParseStatement("QueryProgressEventHandler OnQueryProgress = QueryProgress;"));
        if (includeProgressContextAlias)
            statements.Add(
                SyntaxFactory.ParseStatement(
                    usesTolerantInterpretation
                        ? $"var __musoqProgressContext = global::Musoq.Runtime.TolerantInterpretation.Bind(token, OnQueryProgress, {sender}, \"{escapedQueryIdentifier}\");"
                        : $"var __musoqProgressContext = OnQueryProgress == null ? null : new QueryRunContext(token, queryProgress: OnQueryProgress, sender: {sender}, queryId: \"{escapedQueryIdentifier}\");"
                )
            );
        if (includePhaseAlias)
            statements.Add(
                SyntaxFactory.ParseStatement("Action<string, QueryPhase> OnPhaseChanged = this.OnPhaseChanged;")
            );
        return statements;
    }
}
