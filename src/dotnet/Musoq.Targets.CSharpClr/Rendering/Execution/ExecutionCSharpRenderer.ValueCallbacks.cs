using System.Collections.Generic;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Musoq.Targets.CSharpClr;

public sealed partial class ExecutionCSharpRenderer
{
    internal StatementSyntax RenderValueCallbacks(ExecutionAppendRow row, ExecutionRenderContext context)
    {
        // Evaluate the complete projection before making any part of a row observable.
        var statements = new List<StatementSyntax>();
        for (var i = 0; i < row.Values.Count; i++)
        {
            var type = row.RowShape.Fields[i].Type.RequireClrType();
            var value = RenderRowConstructorValue(row.Values[i].Value, type, context);
            statements.Add(CreateLocalDeclaration(CreateTypeSyntax(type), $"__musoqColumn{i}", value));
        }
        for (var i = 0; i < row.Values.Count; i++)
            statements.Add(SyntaxFactory.ParseStatement($"consumer.Visit({i}, in __musoqColumn{i});"));
        statements.Add(SyntaxFactory.ParseStatement("if (!consumer.EndRow()) return true;"));
        return SyntaxFactory.Block(statements);
    }
}
